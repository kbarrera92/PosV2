using Microsoft.EntityFrameworkCore.Design;
using Npgsql;
using Pos.Persistence;

namespace Pos.Sync;

/// <summary>Lets <c>dotnet ef</c> build the context; it never opens the connection to add a migration.</summary>
internal sealed class SyncDesignTimeFactory : IDesignTimeDbContextFactory<SyncDbContext>
{
    public SyncDbContext CreateDbContext(string[] args) =>
        new(ModuleDbContextOptions.Create<SyncDbContext>(new NpgsqlConnection()).Options);
}
