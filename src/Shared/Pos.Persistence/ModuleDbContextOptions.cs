using System.Data.Common;
using Microsoft.EntityFrameworkCore;

namespace Pos.Persistence;

/// <summary>The single place where a module context is configured, for the application and for migrations.</summary>
public static class ModuleDbContextOptions
{
    public const string MigrationsHistoryTable = "__ef_migrations_history";

    public static DbContextOptionsBuilder<TContext> Create<TContext>(DbConnection connection)
        where TContext : ModuleDbContext, IModuleSchema
    {
        var builder = new DbContextOptionsBuilder<TContext>();
        builder
            .UseNpgsql(connection, npgsql => npgsql.MigrationsHistoryTable(MigrationsHistoryTable, TContext.Schema))
            .UseSnakeCaseNamingConvention();

        return builder;
    }
}
