using System.Reflection;
using System.Text.Json;
using MongoDB.Driver;
using SharedKernel.Domain;
using SharedKernel.Infrastructure;

namespace ApplicationService.Infrastructure.EventStore;

public sealed class MongoEventStore(IMongoDatabase database, Assembly domainAssembly) : IEventStore
{
    private readonly IMongoCollection<StoredEvent> _events =
        database.GetCollection<StoredEvent>("application_events");

    private readonly Dictionary<string, Type> _eventTypeMap =
        domainAssembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(DomainEvent)) && !t.IsAbstract)
            .ToDictionary(t => t.Name);

    public async Task AppendEventsAsync(string streamId, int expectedVersion,
        IEnumerable<DomainEvent> events, CancellationToken cancellationToken = default)
    {
        var eventList = events.ToList();
        var version = expectedVersion;

        var storedEvents = eventList.Select(e => new StoredEvent
        {
            StreamId = streamId,
            Version = ++version,
            EventType = e.EventType,
            Payload = JsonSerializer.Serialize(e, e.GetType()),
            OccurredAt = e.OccurredAt
        }).ToList();

        try
        {
            await _events.InsertManyAsync(storedEvents, cancellationToken: cancellationToken);
        }
        catch (MongoBulkWriteException ex) when (ex.WriteErrors.Any(e => e.Code == 11000))
        {
            throw new InvalidOperationException(
                $"Optimistic concurrency conflict on stream '{streamId}'.");
        }
    }

    public async Task<IReadOnlyList<DomainEvent>> ReadEventsAsync(string streamId,
        CancellationToken cancellationToken = default)
    {
        var filter = Builders<StoredEvent>.Filter.Eq(e => e.StreamId, streamId);
        var sort = Builders<StoredEvent>.Sort.Ascending(e => e.Version);
        var stored = await _events.Find(filter).Sort(sort).ToListAsync(cancellationToken);

        return stored.Select(Deserialize).ToList();
    }

    public async Task EnsureIndexesAsync(CancellationToken cancellationToken = default)
    {
        var indexModel = new CreateIndexModel<StoredEvent>(
            Builders<StoredEvent>.IndexKeys
                .Ascending(e => e.StreamId)
                .Ascending(e => e.Version),
            new CreateIndexOptions { Unique = true });
        await _events.Indexes.CreateOneAsync(indexModel, cancellationToken: cancellationToken);
    }

    private DomainEvent Deserialize(StoredEvent stored)
    {
        if (!_eventTypeMap.TryGetValue(stored.EventType, out var type))
            throw new InvalidOperationException($"Unknown event type: {stored.EventType}");
        return (DomainEvent)JsonSerializer.Deserialize(stored.Payload, type)!;
    }
}
