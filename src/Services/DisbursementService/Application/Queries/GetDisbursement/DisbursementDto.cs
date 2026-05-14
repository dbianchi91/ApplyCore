namespace DisbursementService.Application.Queries.GetDisbursement;

public sealed record DisbursementDto(
    Guid Id, Guid ApplicationId,
    decimal TotalAmount, string Status,
    int CurrentTranche,
    DateTimeOffset InitiatedAt, DateTimeOffset? CompletedAt);
