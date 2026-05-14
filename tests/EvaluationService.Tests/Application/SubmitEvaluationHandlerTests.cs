using EvaluationService.Application.Abstractions;
using EvaluationService.Application.Commands.SubmitEvaluation;
using EvaluationService.Domain.Aggregates;
using FluentAssertions;
using MassTransit;
using NSubstitute;

namespace EvaluationService.Tests.Application;

public class SubmitEvaluationHandlerTests
{
    private readonly IEvaluationRepository _repository = Substitute.For<IEvaluationRepository>();
    private readonly IPublishEndpoint _publisher = Substitute.For<IPublishEndpoint>();

    [Fact]
    public async Task Handle_ValidApproval_SavesAndPublishes()
    {
        var evaluationCase = EvaluationCase.Open(Guid.NewGuid());
        _repository.FindByIdAsync(evaluationCase.Id, Arg.Any<CancellationToken>())
            .Returns(evaluationCase);

        var handler = new SubmitEvaluationHandler(_repository, _publisher);
        var result = await handler.Handle(
            new SubmitEvaluationCommand(evaluationCase.Id, "Approved", 88m, 50_000m),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _repository.Received(1).SaveAsync(evaluationCase, Arg.Any<CancellationToken>());
        await _publisher.Received(1).Publish(
            Arg.Any<EvaluationService.Contracts.EvaluationCompletedIntegrationEvent>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_EvaluationNotFound_ReturnsFailure()
    {
        _repository.FindByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((EvaluationCase?)null);

        var handler = new SubmitEvaluationHandler(_repository, _publisher);
        var result = await handler.Handle(
            new SubmitEvaluationCommand(Guid.NewGuid(), "Approved", 80m, 40_000m),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        await _publisher.DidNotReceiveWithAnyArgs().Publish(default!, default!);
    }

    [Fact]
    public async Task Handle_InvalidOutcome_ReturnsFailure()
    {
        var evaluationCase = EvaluationCase.Open(Guid.NewGuid());
        _repository.FindByIdAsync(evaluationCase.Id, Arg.Any<CancellationToken>())
            .Returns(evaluationCase);

        var handler = new SubmitEvaluationHandler(_repository, _publisher);
        var result = await handler.Handle(
            new SubmitEvaluationCommand(evaluationCase.Id, "InvalidOutcome", 50m),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
    }
}
