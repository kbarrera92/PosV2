using System.Text.Json;

namespace Pos.Sync.Contracts;

/// <summary>An event as it travels between nodes (design doc 05, section 3).</summary>
public sealed record EventEnvelope(
    Guid EventId,
    Guid OriginNodeId,
    long NodeSeq,
    string EventType,
    string AggregateType,
    Guid AggregateId,
    int SchemaVersion,
    DateTimeOffset OccurredAt,
    JsonElement Payload);
