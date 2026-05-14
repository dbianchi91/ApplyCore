using ApplicationService.Application.Commands.UpdateApplicationStatus;
using ApplicationService.Application.Consumers;
using EvaluationService.Contracts;
using FluentAssertions;
using MassTransit;
using MediatR;
using NSubstitute;
using SharedKernel.Application;

namespace ApplicationService.Tests.Application;

public class EvaluationCompletedFaultConsumerTests
{
    [Fact]
    public async Task Consume_Fault_SendsEvaluationFailedCommand()
    {
        var sender = Substitute.For<ISender>();
        var applicationId = Guid.NewGuid();

        sender.Send(Arg.Any<UpdateApplicationStatusCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        var consumer = new EvaluationCompletedFaultConsumer(sender);

        var faultMessage = Substitute.For<ConsumeContext<Fault<EvaluationCompletedIntegrationEvent>>>();
        var innerMessage = new EvaluationCompletedIntegrationEvent(
            Guid.NewGuid(), applicationId, "Approved", 90m, 50_000m, null, DateTimeOffset.UtcNow);
        var fault = Substitute.For<Fault<EvaluationCompletedIntegrationEvent>>();
        fault.Message.Returns(innerMessage);
        faultMessage.Message.Returns(fault);
        faultMessage.CancellationToken.Returns(CancellationToken.None);

        await consumer.Consume(faultMessage);

        await sender.Received(1).Send(
            Arg.Is<UpdateApplicationStatusCommand>(c =>
                c.ApplicationId == applicationId && c.NewStatus == "EvaluationFailed"),
            Arg.Any<CancellationToken>());
    }
}
