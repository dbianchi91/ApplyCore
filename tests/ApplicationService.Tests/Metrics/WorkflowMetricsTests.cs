using System.Diagnostics.Metrics;
using FluentAssertions;
using SharedKernel.Observability;

namespace ApplicationService.Tests.Metrics;

public sealed class WorkflowMetricsTests : IDisposable
{
    private readonly BusinessMetrics _metrics = new();

    [Fact]
    public void RecordApplicationCompletionDuration_EmitsHistogramWithStatusTag()
    {
        var recorded = new List<(double Value, string Status)>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, l) =>
        {
            if (instrument.Name == "applycore.application.completion.duration")
                l.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<double>((_, value, tags, _) =>
        {
            var tagsArray = tags.ToArray();
            var status = tagsArray.FirstOrDefault(t => t.Key == "application.status").Value as string ?? "";
            recorded.Add((value, status));
        });
        listener.Start();

        _metrics.RecordApplicationCompletionDuration(12.5, "Approved");

        recorded.Should().ContainSingle().Which.Should().Be((12.5, "Approved"));
    }

    [Fact]
    public void RecordWorkflowPhaseFailure_EmitsCounterWithPhaseName()
    {
        var recorded = new List<string>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, l) =>
        {
            if (instrument.Name == "applycore.workflow.phase.failures")
                l.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<long>((_, _, tags, _) =>
        {
            var tagsArray = tags.ToArray();
            var phase = tagsArray.FirstOrDefault(t => t.Key == "phase.name").Value as string ?? "";
            recorded.Add(phase);
        });
        listener.Start();

        _metrics.RecordWorkflowPhaseFailure("EvaluationPhase", "ScoreThresholdNotMet");

        recorded.Should().ContainSingle().Which.Should().Be("EvaluationPhase");
    }

    public void Dispose() => _metrics.Dispose();
}
