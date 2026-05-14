using MassTransit;

namespace DisbursementService.Application.Sagas;

public sealed class DisbursementSagaState : SagaStateMachineInstance, ISagaVersion
{
    public Guid CorrelationId { get; set; }
    public string CurrentState { get; set; } = null!;
    public int Version { get; set; }
    public Guid ApplicationId { get; set; }
    public decimal ApprovedAmount { get; set; }
    public string? FailureReason { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}
