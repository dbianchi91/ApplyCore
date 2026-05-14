using Xunit;
using EvaluationService.Domain.Aggregates;
using EvaluationService.Domain.Events;
using EvaluationService.Domain.ValueObjects;
using FluentAssertions;

namespace EvaluationService.Tests.Domain;

public class EvaluationCaseTests
{
    [Fact]
    public void Open_CreatesEvaluationCase_WithPendingStatus()
    {
        var applicationId = Guid.NewGuid();
        var evaluationCase = EvaluationCase.Open(applicationId);

        evaluationCase.ApplicationId.Should().Be(applicationId);
        evaluationCase.Outcome.Should().Be(EvaluationOutcome.Pending);
        evaluationCase.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Complete_WithApproved_RaisesEvaluationCompletedEvent()
    {
        var evaluationCase = EvaluationCase.Open(Guid.NewGuid());
        evaluationCase.Complete(EvaluationOutcome.Approved, 85.5m, 50_000m);

        evaluationCase.Outcome.Should().Be(EvaluationOutcome.Approved);
        evaluationCase.Score.Should().Be(85.5m);
        evaluationCase.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<EvaluationCompleted>();
    }

    [Fact]
    public void Complete_WithRejected_RaisesEvaluationCompletedEvent()
    {
        var evaluationCase = EvaluationCase.Open(Guid.NewGuid());
        evaluationCase.Complete(EvaluationOutcome.Rejected, 30m, null, "Score below threshold.");

        evaluationCase.Outcome.Should().Be(EvaluationOutcome.Rejected);
        evaluationCase.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<EvaluationCompleted>();
    }
}
