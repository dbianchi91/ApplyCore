using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace DisbursementService.Infrastructure.EventStore;

public sealed class StoredEvent
{
    [BsonId]
    public ObjectId Id { get; set; }

    [BsonElement("streamId")]
    public string StreamId { get; set; } = null!;

    [BsonElement("version")]
    public int Version { get; set; }

    [BsonElement("eventType")]
    public string EventType { get; set; } = null!;

    [BsonElement("payload")]
    public string Payload { get; set; } = null!;

    [BsonElement("occurredAt")]
    public DateTimeOffset OccurredAt { get; set; }

    [BsonElement("correlationId")]
    public string? CorrelationId { get; set; }
}
