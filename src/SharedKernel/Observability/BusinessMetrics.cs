using System.Diagnostics.Metrics;

namespace SharedKernel.Observability;

public sealed class BusinessMetrics : IDisposable
{
    public const string MeterName = "ApplyCore";

    private readonly Meter _meter;
    private readonly Counter<long> _validationErrors;
    private readonly Histogram<double> _applicationCompletionDuration;
    private readonly Counter<long> _workflowPhaseFailures;

    public BusinessMetrics()
    {
        _meter = new Meter(MeterName, "1.0.0");

        _validationErrors = _meter.CreateCounter<long>(
            "applycore.validation.errors",
            unit: "{error}",
            description: "Validation errors by FluentValidation property and error code");

        _applicationCompletionDuration = _meter.CreateHistogram<double>(
            "applycore.application.completion.duration",
            unit: "s",
            description: "Seconds from application creation to final status");

        _workflowPhaseFailures = _meter.CreateCounter<long>(
            "applycore.workflow.phase.failures",
            unit: "{failure}",
            description: "Workflow phase failures by phase name and reason");
    }

    public void RecordValidationError(string propertyName, string errorCode) =>
        _validationErrors.Add(1,
            new KeyValuePair<string, object?>("property.name", propertyName),
            new KeyValuePair<string, object?>("error.code", errorCode));

    public void RecordApplicationCompletionDuration(double seconds, string status) =>
        _applicationCompletionDuration.Record(seconds,
            new KeyValuePair<string, object?>("application.status", status));

    public void RecordWorkflowPhaseFailure(string phaseName, string failureReason) =>
        _workflowPhaseFailures.Add(1,
            new KeyValuePair<string, object?>("phase.name", phaseName),
            new KeyValuePair<string, object?>("failure.reason", failureReason));

    public void Dispose() => _meter.Dispose();
}
