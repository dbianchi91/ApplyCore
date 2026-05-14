using SharedKernel.Domain;

namespace SharedKernel.Infrastructure;

public interface IEventStore
{
    Task AppendEventsAsync(string streamId, int expectedVersion,
        IEnumerable<DomainEvent> events, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DomainEvent>> ReadEventsAsync(string streamId,
        CancellationToken cancellationToken = default);
}
