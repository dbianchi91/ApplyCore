namespace ApplicationService.Application.Queries.GetApplication;

public sealed record ApplicationDto(
    Guid Id, Guid StartupId, Guid ProgramId,
    decimal RequestedAmount, decimal? ApprovedAmount,
    string Status, DateTimeOffset SubmittedAt, int Version);
