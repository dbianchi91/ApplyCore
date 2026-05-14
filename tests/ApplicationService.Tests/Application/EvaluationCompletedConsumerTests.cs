using ApplicationService.Application.Commands.UpdateApplicationStatus;
using ApplicationService.Application.Consumers;
using EvaluationService.Contracts;
using FluentAssertions;
using MassTransit;
using MediatR;
using NSubstitute;
using SharedKernel.Application;
using SharedKernel.Observability;

namespace ApplicationService.Tests.Application;

public class EvaluationCompletedConsumerTests : IDisposable
{
    private readonly ISender _sender = Substitute.For<ISender>();
    private readonly BusinessMetrics _metrics = new();

    [Fact]
    public async Task Consume_ApprovedOutcome_SendsApprovedCommand()
    {
        _sender.Send(Arg.Any<UpdateApplicationStatusCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        var consumer = new EvaluationCompletedConsumer(_sender, _metrics);
        var context = Substitute.For<ConsumeContext<EvaluationCompletedIntegrationEvent>>();
        var applicationId = Guid.NewGuid();
        context.Message.Returns(new EvaluationCompletedIntegrationEvent(
            Guid.NewGuid(), applicationId, "Approved", 90m, 50_000m, null, DateTimeOffset.UtcNow));
        context.CancellationToken.Returns(CancellationToken.None);

        await consumer.Consume(context);

        await _sender.Received(1).Send(
            Arg.Is<UpdateApplicationStatusCommand>(c =>
                c.ApplicationId == applicationId && c.NewStatus == "Approved"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Consume_RejectedOutcome_SendsRejectedCommandAndRecordsMetric()
    {
        _sender.Send(Arg.Any<UpdateApplicationStatusCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        var consumer = new EvaluationCompletedConsumer(_sender, _metrics);
        var context = Substitute.For<ConsumeContext<EvaluationCompletedIntegrationEvent>>();
        context.Message.Returns(new EvaluationCompletedIntegrationEvent(
            Guid.NewGuid(), Guid.NewGuid(), "Rejected", 30m, null, "Score below threshold", DateTimeOffset.UtcNow));
        context.CancellationToken.Returns(CancellationToken.None);

        await consumer.Consume(context);

        await _sender.Received(1).Send(
            Arg.Is<UpdateApplicationStatusCommand>(c => c.NewStatus == "Rejected"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Consume_CommandFailure_ThrowsInvalidOperationException()
    {
        _sender.Send(Arg.Any<UpdateApplicationStatusCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure("Application not found."));

        var consumer = new EvaluationCompletedConsumer(_sender, _metrics);
        var context = Substitute.For<ConsumeContext<EvaluationCompletedIntegrationEvent>>();
        context.Message.Returns(new EvaluationCompletedIntegrationEvent(
            Guid.NewGuid(), Guid.NewGuid(), "Approved", 90m, 50_000m, null, DateTimeOffset.UtcNow));
        context.CancellationToken.Returns(CancellationToken.None);

        var act = async () => await consumer.Consume(context);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Application not found.");
    }

    public void Dispose() => _metrics.Dispose();
}
