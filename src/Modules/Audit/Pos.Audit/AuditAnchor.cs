namespace Pos.Audit;

/// <summary>The last hash of a node as known by the central; written from H5 on.</summary>
public sealed class AuditAnchor
{
    public Guid NodeId { get; init; }

    public byte[] LastHash { get; set; } = [];

    public DateOnly LastDate { get; set; }
}
