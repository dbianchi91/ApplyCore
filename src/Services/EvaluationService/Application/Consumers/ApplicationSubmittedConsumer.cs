using ApplicationService.Contracts;
using EvaluationService.Application.Abstractions;
using EvaluationService.Domain.Aggregates;
using MassTransit;

namespace EvaluationService.Application.Consumers;

public sealed class ApplicationSubmittedConsumer(IEvaluationRepository repository)
    : IConsumer<ApplicationSubmittedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<ApplicationSubmittedIntegrationEvent> context)
    {
        var existing = await repository.FindByApplicationIdAsync(
            context.Message.ApplicationId, context.CancellationToken);
        if (existing is not null) return;

        var evaluationCase = EvaluationCase.Open(context.Message.ApplicationId);
        await repository.SaveAsync(evaluationCase, context.CancellationToken);
    }
}
