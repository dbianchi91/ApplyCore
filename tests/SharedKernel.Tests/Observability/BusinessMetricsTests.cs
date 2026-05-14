using System.Diagnostics.Metrics;
using FluentAssertions;
using SharedKernel.Observability;

namespace SharedKernel.Tests.Observability;

public sealed class BusinessMetricsTests : IDisposable
{
    private readonly BusinessMetrics _metrics = new();

    [Fact]
    public void RecordValidationError_IncrementsCounter()
    {
        var recorded = new List<(long Value, KeyValuePair<string, object?>[] Tags)>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, l) =>
        {
            if (instrument.Meter.Name == BusinessMetrics.MeterName &&
                instrument.Name == "applycore.validation.errors")
                l.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<long>((_, value, tags, _) =>
            recorded.Add((value, tags.ToArray())));
        listener.Start();

        _metrics.RecordValidationError("Email", "NotEmptyValidator");

        recorded.Should().ContainSingle();
        recorded[0].Value.Should().Be(1);
        recorded[0].Tags.Should().Contain(t => t.Key == "property.name" && (string)t.Value! == "Email");
        recorded[0].Tags.Should().Contain(t => t.Key == "error.code" && (string)t.Value! == "NotEmptyValidator");
    }

    [Fact]
    public void RecordApplicationCompletionDuration_RecordsHistogram()
    {
        var recorded = new List<double>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, l) =>
        {
            if (instrument.Meter.Name == BusinessMetrics.MeterName &&
                instrument.Name == "applycore.application.completion.duration")
                l.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<double>((_, value, _, _) =>
            recorded.Add(value));
        listener.Start();

        _metrics.RecordApplicationCompletionDuration(4.5, "Submitted");

        recorded.Should().ContainSingle().Which.Should().Be(4.5);
    }

    [Fact]
    public void RecordWorkflowPhaseFailure_IncrementsCounter()
    {
        var recorded = new List<(long Value, KeyValuePair<string, object?>[] Tags)>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, l) =>
        {
            if (instrument.Meter.Name == BusinessMetrics.MeterName &&
                instrument.Name == "applycore.workflow.phase.failures")
                l.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<long>((_, value, tags, _) =>
            recorded.Add((value, tags.ToArray())));
        listener.Start();

        _metrics.RecordWorkflowPhaseFailure("EvaluationPhase", "ScoreThresholdNotMet");

        recorded.Should().ContainSingle();
        recorded[0].Tags.Should().Contain(t => t.Key == "phase.name" && (string)t.Value! == "EvaluationPhase");
        recorded[0].Tags.Should().Contain(t => t.Key == "failure.reason" && (string)t.Value! == "ScoreThresholdNotMet");
    }

    public void Dispose() => _metrics.Dispose();
}
