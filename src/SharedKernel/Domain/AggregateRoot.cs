namespace SharedKernel.Domain;

public abstract class AggregateRoot<TId>
{
    private readonly List<DomainEvent> _domainEvents = [];

    public TId Id { get; protected set; } = default!;
    public int Version { get; protected set; }

    public IReadOnlyList<DomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void RaiseDomainEvent(DomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
        Apply(domainEvent);
        Version++;
    }

    protected abstract void Apply(DomainEvent domainEvent);
    public void ClearDomainEvents() => _domainEvents.Clear();
}
