using Pos.Kernel.Time;

namespace Pos.Kernel.Nodes;

/// <summary>This installation's node and the company time zone. Implemented by the Org module.</summary>
public interface INodeContext
{
    ValueTask<NodeIdentity> GetAsync(CancellationToken cancellationToken);
}

public sealed record NodeIdentity(Guid NodeId, BusinessTimeZone TimeZone);
