using SharedKernel.Domain;
using StartupRegistryService.Domain.Events;
using StartupRegistryService.Domain.ValueObjects;

namespace StartupRegistryService.Domain.Aggregates;

public sealed class Startup : AggregateRoot<Guid>
{
    public string LegalName { get; private set; } = null!;
    public VatNumber VatNumber { get; private set; } = null!;
    public DateOnly IncorporationDate { get; private set; }
    public StartupStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private Startup() { }

    public static Startup Register(string legalName, VatNumber vatNumber, DateOnly incorporationDate)
    {
        var startup = new Startup
        {
            Id = Guid.NewGuid(),
            LegalName = legalName,
            VatNumber = vatNumber,
            IncorporationDate = incorporationDate,
            Status = StartupStatus.Active,
            CreatedAt = DateTimeOffset.UtcNow
        };
        startup.RaiseDomainEvent(new StartupRegistered(startup.Id, legalName, vatNumber.Value));
        return startup;
    }

    public void Suspend() => Status = StartupStatus.Suspended;

    protected override void Apply(DomainEvent domainEvent) { }
}
