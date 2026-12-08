using System.Text.Json;
using Pos.Kernel.Ids;
using Pos.Sync.Contracts;

namespace Pos.Sync;

internal sealed class Outbox(SyncDbContext context, IIdGenerator ids, TimeProvider clock) : IOutbox
{
    // The wire format of every payload: changing it is a change of schema version.
    private static readonly JsonSerializerOptions PayloadFormat = new(JsonSerializerDefaults.Web);

    public async Task AddAsync<TEvent>(TEvent syncEvent, Guid? targetNodeId, CancellationToken cancellationToken)
        where TEvent : ISyncEvent
    {
        ArgumentNullException.ThrowIfNull(syncEvent);

        if (context.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("An event is written only inside the transaction of its operation.");
        }

        context.Outbox.Add(new OutboxMessage
        {
            EventId = ids.NewId(),
            TargetNodeId = targetNodeId,
            AggregateType = TEvent.AggregateType,
            AggregateId = syncEvent.AggregateId,
            EventType = TEvent.EventType,
            SchemaVersion = TEvent.SchemaVersion,
            OccurredAt = clock.GetUtcNow(),
            Payload = JsonSerializer.Serialize(syncEvent, PayloadFormat),
        });

        await context.SaveChangesAsync(cancellationToken);
    }
}
