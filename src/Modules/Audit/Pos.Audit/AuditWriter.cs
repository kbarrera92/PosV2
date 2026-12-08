using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Pos.Audit.Contracts;
using Pos.Kernel.Ids;
using Pos.Kernel.Nodes;
using Pos.Kernel.Time;

namespace Pos.Audit;

internal sealed class AuditWriter(AuditDbContext context, INodeContext nodes, IIdGenerator ids, TimeProvider clock)
    : IAuditWriter
{
    // First key of the two-key advisory lock; the second one identifies the node.
    private const int LockSpace = 0x41554454;

    private static readonly JsonSerializerOptions DocumentFormat = new(JsonSerializerDefaults.Web);

    public async Task WriteAsync(AuditRecord record, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(record);

        if (context.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("An audit record is written only inside the transaction of its operation.");
        }

        var node = await nodes.GetAsync(cancellationToken);

        // Held until the transaction ends, so the next writer reads this entry as the head.
        await context.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock({LockSpace}, hashtext({node.NodeId.ToString()}))", cancellationToken);

        var head = await context.Entries
            .Where(e => e.NodeId == node.NodeId)
            .OrderByDescending(e => e.Seq)
            .Select(e => new { e.Seq, e.Hash })
            .FirstOrDefaultAsync(cancellationToken);

        // timestamptz keeps microseconds: the hash must cover what will be read back.
        var now = clock.GetUtcNow();
        now = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));

        var entry = new AuditEntry
        {
            Id = ids.NewId(),
            BusinessDate = BusinessDate.From(now, node.TimeZone),
            OccurredAt = now,
            NodeId = node.NodeId,
            Seq = (head?.Seq ?? 0) + 1,
            UserId = record.UserId,
            AuthorizedBy = record.AuthorizedBy,
            Action = record.Action,
            EntityType = record.EntityType,
            EntityId = record.EntityId,
            Before = Serialize(record.Before),
            After = Serialize(record.After),
            Reason = record.Reason,
            Device = record.DeviceId,
            PrevHash = head?.Hash ?? new byte[AuditHash.Length],
        };
        entry.Hash = AuditHash.Compute(entry);

        context.Entries.Add(entry);
        await context.SaveChangesAsync(cancellationToken);
    }

    // A JSON null is stored as no document, so that both read back the same.
    private static string? Serialize(object? value)
    {
        var json = value is null ? null : JsonSerializer.Serialize(value, value.GetType(), DocumentFormat);
        return json == "null" ? null : json;
    }
}
