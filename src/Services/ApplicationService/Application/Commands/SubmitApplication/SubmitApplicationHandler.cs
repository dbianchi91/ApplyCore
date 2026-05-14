using ApplicationService.Application.Abstractions;
using ApplicationService.Contracts;
using MassTransit;
using MediatR;
using SharedKernel.Application;
using SharedKernel.Observability;
using ApplicationDomain = ApplicationService.Domain.Aggregates.Application;

namespace ApplicationService.Application.Commands.SubmitApplication;

public sealed class SubmitApplicationHandler(
    IApplicationRepository repository,
    IPublishEndpoint publisher,
    BusinessMetrics metrics) : IRequestHandler<SubmitApplicationCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(SubmitApplicationCommand request, CancellationToken cancellationToken)
    {
        DateTimeOffset start = DateTimeOffset.UtcNow;

        var application = ApplicationDomain.Submit(
            request.StartupId, request.ProgramId, request.RequestedAmount, request.Pitch);

        await repository.SaveAsync(application, cancellationToken);

        metrics.RecordApplicationCompletionDuration(
            (DateTimeOffset.UtcNow - start).TotalSeconds, "Submitted");

        await publisher.Publish(new ApplicationSubmittedIntegrationEvent(
            application.Id, application.StartupId, application.ProgramId,
            application.RequestedAmount, application.SubmittedAt), cancellationToken);

        return Result.Success(application.Id);
    }
}
