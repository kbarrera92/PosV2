using Microsoft.EntityFrameworkCore;
using Pos.Kernel.Results;
using Pos.Persistence;

namespace Pos.Sync;

/// <summary>
/// Gives committed events their consecutive <c>node_seq</c> (design doc 04, section 12; decision
/// D170). Events of one aggregate keep the order in which they were written; unrelated ones may
/// not follow <c>local_id</c>, so whoever sends them must go by <c>node_seq</c>.
/// </summary>
public sealed class OutboxDispatcher(DbSession session, SyncDbContext context)
{
    /// <summary>Advisory lock that leaves a single dispatcher at a time, across processes.</summary>
    public const long LockKey = 0x504F_5353_594E_4301;

    /// <returns>How many events were numbered.</returns>
    public async Task<int> DispatchAsync(int batchSize, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchSize);

        var result = await session.ExecuteAsync(
            async ct =>
            {
                // A statement of its own: the next one must take its snapshot with the lock held.
                await context.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({LockKey})", ct);

                return Result.Success(await context.Database.ExecuteSqlAsync(NumberPending(batchSize), ct));
            },
            cancellationToken);

        return result.Value;
    }

    // A row is settled when every transaction older than its writer has ended; one whose id this
    // cluster has not reached comes from a restored dump. Numbering stops at the first unsettled
    // row, so that a later event of an aggregate never gets ahead of an earlier one.
    private static FormattableString NumberPending(int batchSize) =>
        $"""
        WITH pending AS (
            SELECT local_id,
                   xact_id >= pg_snapshot_xmin(pg_current_snapshot())
                       AND xact_id < pg_snapshot_xmax(pg_current_snapshot()) AS unsettled
            FROM sync.outbox
            WHERE node_seq IS NULL
            ORDER BY local_id
            LIMIT {batchSize}
        ),
        ready AS (
            SELECT local_id, row_number() OVER (ORDER BY local_id) AS position
            FROM pending
            WHERE local_id < ALL (SELECT local_id FROM pending WHERE unsettled)
        )
        UPDATE sync.outbox AS o
        SET node_seq = (SELECT coalesce(max(node_seq), 0) FROM sync.outbox) + ready.position
        FROM ready
        WHERE o.local_id = ready.local_id
        """;
}
