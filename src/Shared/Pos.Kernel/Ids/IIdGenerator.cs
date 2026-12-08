namespace Pos.Kernel.Ids;

/// <summary>Creates identifiers for rows and events built in application code.</summary>
public interface IIdGenerator
{
    Guid NewId();
}
