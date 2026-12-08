using System.Data.Common;

namespace Pos.Persistence.Migrations;

/// <summary>
/// One module in the fixed migration order. Its context's constructor takes only the options:
/// <c>migrate</c> has no service provider to supply anything else.
/// </summary>
public sealed class ModuleMigration
{
    private readonly Func<DbConnection, ModuleDbContext> _createContext;

    private ModuleMigration(string schema, TablePrivileges privileges, Func<DbConnection, ModuleDbContext> createContext)
    {
        Schema = schema;
        Privileges = privileges;
        _createContext = createContext;
    }

    public string Schema { get; }

    public TablePrivileges Privileges { get; }

    public static ModuleMigration For<TContext>(TablePrivileges privileges = TablePrivileges.All)
        where TContext : ModuleDbContext, IModuleSchema =>
        new(
            TContext.Schema,
            privileges,
            connection => (ModuleDbContext)Activator.CreateInstance(
                typeof(TContext), ModuleDbContextOptions.Create<TContext>(connection).Options)!);

    internal ModuleDbContext CreateContext(DbConnection connection) => _createContext(connection);
}
