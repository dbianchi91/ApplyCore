using ApplicationService.Application.Commands.UpdateApplicationStatus;
using EvaluationService.Contracts;
using MassTransit;
using MediatR;
using SharedKernel.Observability;

namespace ApplicationService.Application.Consumers;

public sealed class EvaluationCompletedConsumer(ISender sender, BusinessMetrics metrics) : IConsumer<EvaluationCompletedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<EvaluationCompletedIntegrationEvent> context)
    {
        var msg = context.Message;
        var command = msg.Outcome == "Approved"
            ? new UpdateApplicationStatusCommand(msg.ApplicationId, "Approved", msg.ApprovedAmount)
            : new UpdateApplicationStatusCommand(msg.ApplicationId, "Rejected", RejectionReason: msg.Reason);

        var result = await sender.Send(command, context.CancellationToken);
        if (result.IsFailure)
            throw new InvalidOperationException(result.Error);

        if (msg.Outcome != "Approved")
            metrics.RecordWorkflowPhaseFailure("EvaluationPhase", msg.Reason ?? "Unknown");
    }
}
