using System.Text;
using HealthChecks.UI.Client;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using NotificationService.Application.Consumers;
using NotificationService.Infrastructure.Notifications;
using NotificationService.Infrastructure.OutboxProcessor;
using NotificationService.Infrastructure.Persistence;
using Serilog;
using Serilog.Formatting.Json;
using Serilog.Sinks.OpenTelemetry;
using SharedKernel.Observability;

Log.Logger = new LoggerConfiguration().WriteTo.Console(new JsonFormatter()).CreateBootstrapLogger();

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) =>
{
    var otlpEndpoint = ctx.Configuration["OpenTelemetry:OtlpEndpoint"] ?? "http://localhost:18890";
    cfg.ReadFrom.Configuration(ctx.Configuration)
       .Enrich.FromLogContext()
       .Enrich.WithProperty("Service", "NotificationService")
       .WriteTo.Console(new JsonFormatter())
       .WriteTo.OpenTelemetry(otel =>
       {
           otel.Endpoint = $"{otlpEndpoint}/v1/logs";
           otel.Protocol = OtlpProtocol.HttpProtobuf;
           otel.ResourceAttributes = new Dictionary<string, object>
           {
               ["service.name"] = "NotificationService",
               ["service.version"] = ctx.Configuration["OpenTelemetry:ServiceVersion"] ?? "1.0.0"
           };
       });
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddObservability(builder.Configuration, "NotificationService");
builder.Services.AddSwaggerGen();

// PostgreSQL (outbox)
builder.Services.AddDbContext<NotificationDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Database")));

builder.Services.AddScoped<IOutboxRepository, OutboxRepository>();
builder.Services.AddSingleton<INotificationSender, ConsoleNotificationSender>();
builder.Services.AddHostedService<OutboxProcessorService>();

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<ApplicationSubmittedNotificationConsumer>();
    x.AddConsumer<EvaluationCompletedNotificationConsumer>();
    x.AddConsumer<DisbursementCompletedNotificationConsumer>();
    x.AddConsumer<DisbursementFailedNotificationConsumer>();
    x.AddConsumer<StartupRegisteredNotificationConsumer>();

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
    .AddNpgSql(builder.Configuration.GetConnectionString("Database")!, name: "postgres", tags: ["ready"], timeout: TimeSpan.FromSeconds(5));

var app = builder.Build();

app.UseCorrelationId();
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }

app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = hc => hc.Tags.Contains("ready"),
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});
app.MapObservabilityEndpoints();

using (var scope = app.Services.CreateScope())
    await scope.ServiceProvider.GetRequiredService<NotificationDbContext>().Database.MigrateAsync();

app.Run();
