using Pos.Persistence.Migrations;
using Pos.Sync;

namespace Pos.Server.Persistence;

/// <summary>
/// The fixed order in which module migrations are applied. A module is added when it is built;
/// the planned order for H1 is Org, Identity, Audit, Sync.
/// </summary>
internal static class ModuleOrder
{
    public static IReadOnlyList<ModuleMigration> Modules { get; } =
    [
        ModuleMigration.For<SyncDbContext>(TablePrivileges.Select | TablePrivileges.Insert | TablePrivileges.Update),
    ];
}
