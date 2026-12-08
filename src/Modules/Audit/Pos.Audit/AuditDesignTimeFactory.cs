using Microsoft.EntityFrameworkCore.Design;
using Npgsql;
using Pos.Persistence;

namespace Pos.Audit;

/// <summary>Lets <c>dotnet ef</c> build the context; it never opens the connection to add a migration.</summary>
internal sealed class AuditDesignTimeFactory : IDesignTimeDbContextFactory<AuditDbContext>
{
    public AuditDbContext CreateDbContext(string[] args) =>
        new(ModuleDbContextOptions.Create<AuditDbContext>(new NpgsqlConnection()).Options);
}
