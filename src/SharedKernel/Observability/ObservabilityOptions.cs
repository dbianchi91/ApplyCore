namespace SharedKernel.Observability;

public sealed class ObservabilityOptions
{
    // OTLP HTTP/protobuf endpoint — Aspire Dashboard listens on 18890 by default
    public string OtlpEndpoint { get; init; } = "http://localhost:18890";
    public string ServiceVersion { get; init; } = "1.0.0";
    // Leave empty to disable Azure Monitor export
    public string AzureMonitorConnectionString { get; init; } = string.Empty;
}
