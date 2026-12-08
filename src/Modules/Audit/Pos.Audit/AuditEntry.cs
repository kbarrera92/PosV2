namespace Pos.Audit;

public sealed class AuditEntry
{
    public Guid Id { get; init; }

    public DateOnly BusinessDate { get; init; }

    public DateTimeOffset OccurredAt { get; init; }

    public Guid NodeId { get; init; }

    /// <summary>Position in the chain of the node, from 1 and without gaps (D172).</summary>
    public long Seq { get; init; }

    public Guid? UserId { get; init; }

    public Guid? AuthorizedBy { get; init; }

    public required string Action { get; init; }

    public required string EntityType { get; init; }

    public Guid? EntityId { get; init; }

    public string? Before { get; init; }

    public string? After { get; init; }

    public string? Reason { get; init; }

    public Guid? Device { get; init; }

    public byte[] PrevHash { get; init; } = [];

    public byte[] Hash { get; set; } = [];
}
