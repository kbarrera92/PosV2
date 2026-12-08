namespace Pos.Audit.Contracts;

public interface IAuditVerifier
{
    /// <summary>
    /// Recomputes the chain of every node and reports its first broken entry. Entries missing at
    /// the end of a chain cannot be seen from here: that is what the anchor is for.
    /// </summary>
    Task<AuditVerification> VerifyAsync(CancellationToken cancellationToken);
}

/// <param name="Entries">How many entries were read.</param>
/// <param name="Breaks">At most one per node; empty when every chain holds.</param>
public sealed record AuditVerification(long Entries, IReadOnlyList<ChainBreak> Breaks);

public sealed record ChainBreak(Guid NodeId, long Seq, Guid EntryId, ChainFault Fault);

public enum ChainFault
{
    /// <summary>An entry is missing or repeated.</summary>
    SequenceBroken,

    /// <summary>The entry does not follow the one before it.</summary>
    PreviousHashMismatch,

    /// <summary>The entry does not match its own hash.</summary>
    ContentAltered,
}
