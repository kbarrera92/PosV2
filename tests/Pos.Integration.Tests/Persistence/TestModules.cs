using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Pos.Persistence;

namespace Pos.Integration.Tests.Persistence;

// Two throwaway modules. Module B has a foreign key to module A, so migrating them
// in the wrong order fails. Their tables are created by hand-written SQL migrations.

public sealed class ItemA
{
    public Guid Id { get; set; }
}

public sealed class ItemB
{
    public Guid Id { get; set; }

    public Guid ItemAId { get; set; }
}

public sealed class ModuleADbContext(DbContextOptions<ModuleADbContext> options)
    : ModuleDbContext(options, Schema), IModuleSchema
{
    public static string Schema => "test_a";

    public DbSet<ItemA> Items => Set<ItemA>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<ItemA>().ToTable("item", table => table.ExcludeFromMigrations());
    }
}

public sealed class ModuleBDbContext(DbContextOptions<ModuleBDbContext> options)
    : ModuleDbContext(options, Schema), IModuleSchema
{
    public static string Schema => "test_b";

    public DbSet<ItemB> Items => Set<ItemB>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<ItemB>().ToTable("item", table => table.ExcludeFromMigrations());
    }
}

[DbContext(typeof(ModuleADbContext))]
[Migration("20260101000000_CreateItemA")]
public sealed class CreateItemA : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("CREATE TABLE test_a.item (id uuid PRIMARY KEY)");
}

[DbContext(typeof(ModuleBDbContext))]
[Migration("20260101000000_CreateItemB")]
public sealed class CreateItemB : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql(
            "CREATE TABLE test_b.item (id uuid PRIMARY KEY, item_a_id uuid NOT NULL REFERENCES test_a.item (id))");
}
