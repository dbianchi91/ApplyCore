using System.Text;
using DisbursementService.Application.Abstractions;
using DisbursementService.Application.Queries.GetDisbursement;
using DisbursementService.Application.Sagas;
using DisbursementService.Infrastructure.EventStore;
using DisbursementService.Infrastructure.Persistence;
using HealthChecks.UI.Client;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Driver;
using Serilog;
using Serilog.Formatting.Json;
using Serilog.Sinks.OpenTelemetry;
using SharedKernel.Infrastructure;
using SharedKernel.Observability;

Log.Logger = new LoggerConfiguration().WriteTo.Console(new JsonFormatter()).CreateBootstrapLogger();

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) =>
{
    var otlpEndpoint = ctx.Configuration["OpenTelemetry:OtlpEndpoint"] ?? "http://localhost:18890";
    cfg.ReadFrom.Configuration(ctx.Configuration)
       .Enrich.FromLogContext()
       .Enrich.WithProperty("Service", "DisbursementService")
       .WriteTo.Console(new JsonFormatter())
       .WriteTo.OpenTelemetry(otel =>
       {
           otel.Endpoint = $"{otlpEndpoint}/v1/logs";
           otel.Protocol = OtlpProtocol.HttpProtobuf;
           otel.ResourceAttributes = new Dictionary<string, object>
           {
               ["service.name"] = "DisbursementService",
               ["service.version"] = ctx.Configuration["OpenTelemetry:ServiceVersion"] ?? "1.0.0"
           };
       });
});

builder.Services.AddControllers();
builder.Services.AddObservability(builder.Configuration, "DisbursementService");
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(GetDisbursementQuery).Assembly));

// MongoDB (event store)
builder.Services.AddSingleton<IMongoClient>(_ =>
    new MongoClient(builder.Configuration.GetConnectionString("MongoDb")));
builder.Services.AddSingleton<IMongoDatabase>(sp =>
    sp.GetRequiredService<IMongoClient>().GetDatabase(
        builder.Configuration["MongoDb:Database"] ?? "disbursement_service"));
builder.Services.AddSingleton<IEventStore, MongoEventStore>();

// PostgreSQL (read model)
builder.Services.AddDbContext<DisbursementReadDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Database")));

builder.Services.AddScoped<IDisbursementReadRepository, DisbursementReadRepository>();

builder.Services.AddMassTransit(x =>
{
    x.AddSagaStateMachine<DisbursementSaga, DisbursementSagaState>()
        .RedisRepository(builder.Configuration.GetConnectionString("Redis")!);

    x.UsingRabbitMq((ctx, cfg) =>
    {
        cfg.Host(builder.Configuration["RabbitMq:Host"], builder.Configuration["RabbitMq:VHost"], h =>
        {
            h.Username(builder.Configuration["RabbitMq:User"]!);
            h.Password(builder.Configuration["RabbitMq:Password"]!);
        });
        cfg.UseMessageRetry(r =>
        {
            r.Immediate(3);
            r.Interval(2, TimeSpan.FromSeconds(5));
        });
        cfg.ConfigureEndpoints(ctx);
    });
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt => opt.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidateAudience = true,
        ValidateLifetime = true, ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Secret"]!))
    });

builder.Services.AddAuthorization();

builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("Database")!, name: "postgres", tags: ["ready"], timeout: TimeSpan.FromSeconds(5))
    .AddMongoDb(sp => sp.GetRequiredService<IMongoClient>(), name: "mongodb", tags: ["ready"], timeout: TimeSpan.FromSeconds(5))
    .AddRedis(builder.Configuration.GetConnectionString("Redis")!, name: "redis", tags: ["ready"], timeout: TimeSpan.FromSeconds(5));

var app = builder.Build();

app.UseCorrelationId();
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = hc => hc.Tags.Contains("ready"),
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});
app.MapObservabilityEndpoints();

using (var scope = app.Services.CreateScope())
    await scope.ServiceProvider.GetRequiredService<DisbursementReadDbContext>().Database.MigrateAsync();

var eventStore = app.Services.GetRequiredService<IEventStore>();
if (eventStore is MongoEventStore mongoEventStore)
    await mongoEventStore.EnsureIndexesAsync();

app.Run();
