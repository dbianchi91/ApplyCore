using ApplicationService.Application.Commands.UpdateApplicationStatus;
using DisbursementService.Contracts;
using MassTransit;
using MediatR;

namespace ApplicationService.Application.Consumers;

public sealed class DisbursementResultConsumer(ISender sender) : IConsumer<DisbursementFailedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<DisbursementFailedIntegrationEvent> context)
    {
        var result = await sender.Send(
            new UpdateApplicationStatusCommand(context.Message.ApplicationId, "DisbursementFailed"),
            context.CancellationToken);

        if (result.IsFailure)
            throw new InvalidOperationException(result.Error);
    }
}
