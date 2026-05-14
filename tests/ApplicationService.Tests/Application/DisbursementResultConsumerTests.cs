using ApplicationService.Application.Commands.UpdateApplicationStatus;
using ApplicationService.Application.Consumers;
using DisbursementService.Contracts;
using FluentAssertions;
using MassTransit;
using MediatR;
using NSubstitute;
using SharedKernel.Application;

namespace ApplicationService.Tests.Application;

public class DisbursementResultConsumerTests
{
    private readonly ISender _sender = Substitute.For<ISender>();

    [Fact]
    public async Task Consume_FailedDisbursement_SendsDisbursementFailedCommand()
    {
        _sender.Send(Arg.Any<UpdateApplicationStatusCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        var consumer = new DisbursementResultConsumer(_sender);
        var context = Substitute.For<ConsumeContext<DisbursementFailedIntegrationEvent>>();
        var applicationId = Guid.NewGuid();
        context.Message.Returns(new DisbursementFailedIntegrationEvent(
            Guid.NewGuid(), applicationId, "Bank transfer failed.", DateTimeOffset.UtcNow));
        context.CancellationToken.Returns(CancellationToken.None);

        await consumer.Consume(context);

        await _sender.Received(1).Send(
            Arg.Is<UpdateApplicationStatusCommand>(c =>
                c.ApplicationId == applicationId && c.NewStatus == "DisbursementFailed"),
            Arg.Any<CancellationToken>());
    }
}
