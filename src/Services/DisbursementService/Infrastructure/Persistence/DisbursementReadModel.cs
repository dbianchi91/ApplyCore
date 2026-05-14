namespace DisbursementService.Infrastructure.Persistence;

public sealed class DisbursementReadModel
{
    public Guid Id { get; set; }
    public Guid ApplicationId { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = null!;
    public int CurrentTranche { get; set; }
    public DateTimeOffset InitiatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}
