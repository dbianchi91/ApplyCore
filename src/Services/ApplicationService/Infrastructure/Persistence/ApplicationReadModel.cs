namespace ApplicationService.Infrastructure.Persistence;

public sealed class ApplicationReadModel
{
    public Guid Id { get; set; }
    public Guid StartupId { get; set; }
    public Guid ProgramId { get; set; }
    public decimal RequestedAmount { get; set; }
    public decimal? ApprovedAmount { get; set; }
    public string Status { get; set; } = null!;
    public DateTimeOffset SubmittedAt { get; set; }
    public int Version { get; set; }
}
