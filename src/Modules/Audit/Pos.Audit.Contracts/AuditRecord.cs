namespace Pos.Audit.Contracts;

/// <summary>
/// What a sensitive action leaves behind (design doc 06, section 4). Node, instant and business
/// date are added by the writer.
/// </summary>
/// <param name="Action">What was done.</param>
/// <param name="EntityType">The kind of thing it was done to.</param>
/// <param name="UserId">Who did it; null when nobody is identified, as in a failed sign-in.</param>
public sealed record AuditRecord(string Action, string EntityType, Guid? UserId)
{
    public Guid? EntityId { get; init; }

    public Guid? AuthorizedBy { get; init; }

    /// <summary>Serialized to JSON. Never pass secrets such as password or PIN hashes.</summary>
    public object? Before { get; init; }

    /// <inheritdoc cref="Before"/>
    public object? After { get; init; }

    /// <summary>Mandatory for the actions of design doc 06, section 3: the caller validates it.</summary>
    public string? Reason { get; init; }

    public Guid? DeviceId { get; init; }
}
