namespace ApplicationService.Contracts;

public sealed record ApplicationSubmittedIntegrationEvent(
    Guid ApplicationId, Guid StartupId, Guid ProgramId,
    decimal RequestedAmount, DateTimeOffset SubmittedAt);

public sealed record ApplicationApprovedIntegrationEvent(
    Guid ApplicationId, Guid StartupId, decimal ApprovedAmount, DateTimeOffset ApprovedAt);

public sealed record ApplicationRejectedIntegrationEvent(
    Guid ApplicationId, string Reason, DateTimeOffset RejectedAt);
