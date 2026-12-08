namespace Pos.Sync;

/// <summary>
/// A row of <c>sync.outbox</c>. The column <c>xact_id</c>, filled by the database and read only by
/// the dispatcher, is not mapped (decision D170).
/// </summary>
public sealed class OutboxMessage
{
    public long LocalId { get; private set; }

    public required Guid EventId { get; init; }

    public long? NodeSeq { get; private set; }

    public Guid? TargetNodeId { get; init; }

    public required string AggregateType { get; init; }

    public required Guid AggregateId { get; init; }

    public required string EventType { get; init; }

    public required int SchemaVersion { get; init; }

    public required DateTimeOffset OccurredAt { get; init; }

    public required string Payload { get; init; }

    public DateTimeOffset? SentAt { get; private set; }
}
