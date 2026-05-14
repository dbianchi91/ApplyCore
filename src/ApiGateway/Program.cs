using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using Serilog;
using Serilog.Formatting.Json;
using Serilog.Sinks.OpenTelemetry;
using SharedKernel.Observability;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(new JsonFormatter())
    .CreateBootstrapLogger();

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) =>
{
    var otlpEndpoint = ctx.Configuration["OpenTelemetry:OtlpEndpoint"] ?? "http://localhost:18890";
    cfg.ReadFrom.Configuration(ctx.Configuration)
       .Enrich.FromLogContext()
       .Enrich.WithProperty("Service", "ApiGateway")
       .WriteTo.Console(new JsonFormatter())
       .WriteTo.OpenTelemetry(otel =>
       {
           otel.Endpoint = $"{otlpEndpoint}/v1/logs";
           otel.Protocol = OtlpProtocol.HttpProtobuf;
           otel.ResourceAttributes = new Dictionary<string, object>
           {
               ["service.name"] = "ApiGateway",
               ["service.version"] = ctx.Configuration["OpenTelemetry:ServiceVersion"] ?? "1.0.0"
           };
       });
});

builder.Configuration.AddJsonFile("ocelot.json", optional: false, reloadOnChange: true);

builder.Services.AddObservability(builder.Configuration, "ApiGateway");

builder.Services
    .AddAuthentication()
    .AddJwtBearer("Bearer", opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Secret"]!))
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddOcelot();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseCorrelationId();
app.UseSerilogRequestLogging();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapObservabilityEndpoints();
await app.UseOcelot();
app.Run();
