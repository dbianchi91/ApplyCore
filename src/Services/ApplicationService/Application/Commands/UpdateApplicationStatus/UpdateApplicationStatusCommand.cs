using SharedKernel.Application;

namespace ApplicationService.Application.Commands.UpdateApplicationStatus;

public sealed record UpdateApplicationStatusCommand(
    Guid ApplicationId, string NewStatus, decimal? ApprovedAmount = null, string? RejectionReason = null)
    : ICommand;
