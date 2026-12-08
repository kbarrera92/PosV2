using Microsoft.EntityFrameworkCore;

namespace Pos.Persistence;

/// <summary>Base class of every module's context: one schema per module (design doc 04, section 1).</summary>
public abstract class ModuleDbContext(DbContextOptions options, string schema) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.HasDefaultSchema(schema);
}
