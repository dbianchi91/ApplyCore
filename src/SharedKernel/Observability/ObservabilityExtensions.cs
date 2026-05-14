using Azure.Monitor.OpenTelemetry.Exporter;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace SharedKernel.Observability;

public static class ObservabilityExtensions
{
    public static IServiceCollection AddObservability(
        this IServiceCollection services,
        IConfiguration configuration,
        string serviceName)
    {
        var options = configuration.GetSection("OpenTelemetry").Get<ObservabilityOptions>()
            ?? new ObservabilityOptions();

        var resourceBuilder = ResourceBuilder.CreateDefault()
            .AddService(serviceName, serviceVersion: options.ServiceVersion)
            .AddTelemetrySdk()
            .AddEnvironmentVariableDetector();

        services.AddOpenTelemetry()
            .WithTracing(tracing =>
            {
                tracing
                    .SetResourceBuilder(resourceBuilder)
                    .AddAspNetCoreInstrumentation(o =>
                    {
                        o.RecordException = true;
                        o.EnrichWithHttpRequest = (activity, request) =>
                        {
                            if (request.Headers.TryGetValue("X-Correlation-ID", out var id))
                                activity.SetTag("correlation.id", id.ToString());
                        };
                    })
                    .AddHttpClientInstrumentation(o => o.RecordException = true)
                    .AddEntityFrameworkCoreInstrumentation(o => o.SetDbStatementForText = false)
                    .AddSource("MassTransit")
                    .AddOtlpExporter(o =>
                    {
                        o.Endpoint = new Uri(options.OtlpEndpoint);
                        o.Protocol = OtlpExportProtocol.HttpProtobuf;
                    });

                if (!string.IsNullOrEmpty(options.AzureMonitorConnectionString))
                    tracing.AddAzureMonitorTraceExporter(o =>
                        o.ConnectionString = options.AzureMonitorConnectionString);
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .SetResourceBuilder(resourceBuilder)
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation()
                    .AddMeter(BusinessMetrics.MeterName)
                    .AddOtlpExporter(o =>
                    {
                        o.Endpoint = new Uri(options.OtlpEndpoint);
                        o.Protocol = OtlpExportProtocol.HttpProtobuf;
                    });

                if (!string.IsNullOrEmpty(options.AzureMonitorConnectionString))
                    metrics.AddAzureMonitorMetricExporter(o =>
                        o.ConnectionString = options.AzureMonitorConnectionString);

                metrics.AddPrometheusExporter();
            });

        services.AddSingleton<BusinessMetrics>();

        return services;
    }

    public static IApplicationBuilder UseCorrelationId(this IApplicationBuilder app)
        => app.UseMiddleware<CorrelationIdMiddleware>();

    public static WebApplication MapObservabilityEndpoints(this WebApplication app)
    {
        app.MapPrometheusScrapingEndpoint("/metrics");
        return app;
    }
}
