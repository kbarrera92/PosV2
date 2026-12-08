using System.Data.Common;

namespace Pos.Persistence.Migrations;

/// <summary>
/// One module in the fixed migration order. Its context's constructor takes only the options:
/// <c>migrate</c> has no service provider to supply anything else.
/// </summary>
public sealed class ModuleMigration
{
    private readonly Func<DbConnection, ModuleDbContext> _createContext;

    private ModuleMigration(
        string schema,
        TablePrivileges privileges,
        IReadOnlyDictionary<string, TablePrivileges> tablePrivileges,
        string? afterGrantSql,
        Func<DbConnection, ModuleDbContext> createContext)
    {
        Schema = schema;
        Privileges = privileges;
        TablePrivileges = tablePrivileges;
        AfterGrantSql = afterGrantSql;
        _createContext = createContext;
    }

    public string Schema { get; }

    public TablePrivileges Privileges { get; }

    /// <summary>The tables whose privileges differ from those of the rest of the schema.</summary>
    public IReadOnlyDictionary<string, TablePrivileges> TablePrivileges { get; }

    /// <summary>
    /// Run as owner on every <c>migrate</c>, once the privileges are set, so that tables it creates
    /// get the default ones.
    /// </summary>
    public string? AfterGrantSql { get; }

    public static ModuleMigration For<TContext>(
        TablePrivileges privileges = Migrations.TablePrivileges.All,
        IReadOnlyDictionary<string, TablePrivileges>? tablePrivileges = null,
        string? afterGrantSql = null)
        where TContext : ModuleDbContext, IModuleSchema =>
        new(
            TContext.Schema,
            privileges,
            tablePrivileges ?? new Dictionary<string, TablePrivileges>(),
            afterGrantSql,
            connection => (ModuleDbContext)Activator.CreateInstance(
                typeof(TContext), ModuleDbContextOptions.Create<TContext>(connection).Options)!);

    internal ModuleDbContext CreateContext(DbConnection connection) => _createContext(connection);
}
