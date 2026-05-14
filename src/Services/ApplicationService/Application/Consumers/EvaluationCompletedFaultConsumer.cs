using ApplicationService.Application.Commands.UpdateApplicationStatus;
using EvaluationService.Contracts;
using MassTransit;
using MediatR;

namespace ApplicationService.Application.Consumers;

public sealed class EvaluationCompletedFaultConsumer(ISender sender)
    : IConsumer<Fault<EvaluationCompletedIntegrationEvent>>
{
    public async Task Consume(ConsumeContext<Fault<EvaluationCompletedIntegrationEvent>> context)
    {
        var applicationId = context.Message.Message.ApplicationId;
        await sender.Send(
            new UpdateApplicationStatusCommand(applicationId, "EvaluationFailed"),
            context.CancellationToken);
    }
}
