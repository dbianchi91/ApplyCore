using ApplicationService.Application.Abstractions;
using ApplicationService.Contracts;
using MassTransit;
using MediatR;
using SharedKernel.Application;

namespace ApplicationService.Application.Commands.UpdateApplicationStatus;

public sealed class UpdateApplicationStatusHandler(
    IApplicationRepository repository,
    IPublishEndpoint publisher) : IRequestHandler<UpdateApplicationStatusCommand, Result>
{
    public async Task<Result> Handle(UpdateApplicationStatusCommand request, CancellationToken cancellationToken)
    {
        var app = await repository.FindByIdAsync(request.ApplicationId, cancellationToken);
        if (app is null)
            return Result.Failure($"Application {request.ApplicationId} not found.");

        switch (request.NewStatus)
        {
            case ApplicationStatusTransitions.Approved when request.ApprovedAmount.HasValue:
                app.Approve(request.ApprovedAmount.Value);
                await repository.SaveAsync(app, cancellationToken);
                await publisher.Publish(new ApplicationApprovedIntegrationEvent(
                    app.Id, app.StartupId, request.ApprovedAmount.Value, DateTimeOffset.UtcNow), cancellationToken);
                break;
            case ApplicationStatusTransitions.Rejected:
                app.Reject(request.RejectionReason ?? "No reason provided.");
                await repository.SaveAsync(app, cancellationToken);
                await publisher.Publish(new ApplicationRejectedIntegrationEvent(
                    app.Id, request.RejectionReason ?? "No reason provided.", DateTimeOffset.UtcNow), cancellationToken);
                break;
            case ApplicationStatusTransitions.DisbursementFailed:
                app.MarkDisbursementFailed();
                await repository.SaveAsync(app, cancellationToken);
                break;
            default:
                return Result.Failure($"Unknown status transition: {request.NewStatus}");
        }

        return Result.Success();
    }
}
