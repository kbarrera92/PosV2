namespace Pos.Kernel.Ids;

/// <summary>
/// UUIDv7 identifiers. They sort by creation millisecond; two ids from the same millisecond have
/// no guaranteed order, so never use them to order events.
/// </summary>
public sealed class UuidV7Generator(TimeProvider clock) : IIdGenerator
{
    public Guid NewId() => Guid.CreateVersion7(clock.GetUtcNow());
}
