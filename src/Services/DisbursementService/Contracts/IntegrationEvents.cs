namespace DisbursementService.Contracts;

public sealed record DisbursementCompletedIntegrationEvent(
    Guid DisbursementId, Guid ApplicationId, DateTimeOffset CompletedAt);

public sealed record DisbursementFailedIntegrationEvent(
    Guid DisbursementId, Guid ApplicationId, string Reason, DateTimeOffset FailedAt);

// Saga internal commands — interfaces so MassTransit can Init<T> them
public interface IVerifyEligibilityCommand
{
    Guid CorrelationId { get; }
    Guid ApplicationId { get; }
    decimal ApprovedAmount { get; }
}

public interface IRequestLegalApprovalCommand
{
    Guid CorrelationId { get; }
    Guid ApplicationId { get; }
}

public interface IEmitPaymentCommand
{
    Guid CorrelationId { get; }
    Guid ApplicationId { get; }
    decimal Amount { get; }
    int TrancheNumber { get; }
}

// Saga response events (from downstream workers) — records are fine since these are published externally
public sealed record EligibilityVerified(Guid CorrelationId);
public sealed record EligibilityFailed(Guid CorrelationId, string Reason);
public sealed record LegalApprovalGranted(Guid CorrelationId);
public sealed record LegalApprovalDenied(Guid CorrelationId, string Reason);
public sealed record PaymentEmitted(Guid CorrelationId);
public sealed record PaymentFailed(Guid CorrelationId, string Reason);
