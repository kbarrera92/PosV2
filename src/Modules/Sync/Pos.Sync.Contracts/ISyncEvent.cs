namespace Pos.Sync.Contracts;

/// <summary>
/// A business fact that travels between nodes (design doc 05, section 10). Each module declares
/// its events in its own <c>.Contracts</c>; the instance is the payload, with the whole aggregate.
/// </summary>
public interface ISyncEvent
{
    static abstract string EventType { get; }

    static abstract string AggregateType { get; }

    static abstract int SchemaVersion { get; }

    Guid AggregateId { get; }
}
