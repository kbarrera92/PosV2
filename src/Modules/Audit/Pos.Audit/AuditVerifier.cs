using Microsoft.EntityFrameworkCore;
using Pos.Audit.Contracts;

namespace Pos.Audit;

internal sealed class AuditVerifier(AuditDbContext context) : IAuditVerifier
{
    public async Task<AuditVerification> VerifyAsync(CancellationToken cancellationToken)
    {
        var breaks = new List<ChainBreak>();
        var count = 0L;
        Guid? node = null;
        var seq = 0L;
        var previous = new byte[AuditHash.Length];
        var broken = false;

        var entries = context.Entries.AsNoTracking()
            .OrderBy(e => e.NodeId).ThenBy(e => e.Seq)
            .AsAsyncEnumerable();

        await foreach (var entry in entries.WithCancellation(cancellationToken))
        {
            count++;

            if (entry.NodeId != node)
            {
                (node, seq, previous, broken) = (entry.NodeId, 0, new byte[AuditHash.Length], false);
            }

            if (broken)
            {
                continue;
            }

            seq++;
            ChainFault? fault =
                entry.Seq != seq ? ChainFault.SequenceBroken
                : !entry.PrevHash.AsSpan().SequenceEqual(previous) ? ChainFault.PreviousHashMismatch
                : !entry.Hash.AsSpan().SequenceEqual(AuditHash.Compute(entry)) ? ChainFault.ContentAltered
                : null;

            if (fault is { } found)
            {
                breaks.Add(new ChainBreak(entry.NodeId, entry.Seq, entry.Id, found));
                broken = true;
            }

            previous = entry.Hash;
        }

        return new AuditVerification(count, breaks);
    }
}
