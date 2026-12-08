using Npgsql;
using Pos.Persistence.Migrations;

namespace Pos.Integration.Tests.Persistence;

public class DatabaseMigratorTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private const string Insert = "INSERT INTO test_a.item (id) VALUES (uuidv7())";

    private static ModuleMigration A => ModuleMigration.For<ModuleADbContext>();

    private static ModuleMigration B => ModuleMigration.For<ModuleBDbContext>();

    [Fact]
    public async Task Migrate_FixedOrder_AppliesModulesInOrder()
    {
        var database = await TestDatabase.CreateAsync(postgres);

        // B depends on A: the migrator keeps the order it is given, it does not reorder.
        await Assert.ThrowsAsync<PostgresException>(() => database.MigrateAsync(B, A));
        await database.MigrateAsync(A, B);

        Assert.Equal(1L, await database.ScalarAsync<long>("SELECT count(*) FROM test_a.__ef_migrations_history"));
        Assert.Equal(1L, await database.ScalarAsync<long>("SELECT count(*) FROM test_b.__ef_migrations_history"));
    }

    [Fact]
    public async Task Migrate_RunTwice_IsIdempotent()
    {
        var database = await TestDatabase.CreateAsync(postgres);

        await database.MigrateAsync(A, B);
        await database.MigrateAsync(A, B);

        Assert.Equal(1L, await database.ScalarAsync<long>("SELECT count(*) FROM test_a.__ef_migrations_history"));
        await database.AsAppAsync(Insert);
    }

    [Fact]
    public async Task Migrate_NoModules_CreatesAppRoleWithoutAdministrativeRights()
    {
        var database = await TestDatabase.CreateAsync(postgres);

        await database.MigrateAsync();

        await database.AsAppAsync("SELECT 1");
        Assert.True(await database.ScalarAsync<bool>(
            "SELECT NOT (rolsuper OR rolcreatedb OR rolcreaterole OR rolreplication OR rolbypassrls) " +
            "FROM pg_roles WHERE rolname = 'pos_app'"));
    }

    [Fact]
    public async Task Migrate_AppRoleMemberOfAnotherRole_Throws()
    {
        var database = await MigratedAsync(A);
        // Roles belong to the whole server, so the membership is removed afterwards.
        await database.AsOwnerAsync("GRANT pg_read_all_data TO pos_app");

        try
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => database.MigrateAsync(A));
        }
        finally
        {
            await database.AsOwnerAsync("REVOKE pg_read_all_data FROM pos_app");
        }
    }

    [Fact]
    public async Task PosApp_ModuleTable_AllowsDml()
    {
        var database = await MigratedAsync(A);

        await database.AsAppAsync(Insert);
        await database.AsAppAsync("SELECT * FROM test_a.item");
        await database.AsAppAsync("UPDATE test_a.item SET id = id");
        await database.AsAppAsync("DELETE FROM test_a.item");
    }

    [Theory]
    [InlineData("CREATE TABLE public.intruder (id int)")]
    [InlineData("CREATE TABLE test_a.intruder (id int)")]
    [InlineData("CREATE SCHEMA intruder")]
    [InlineData("ALTER TABLE test_a.item ADD COLUMN intruder int")]
    [InlineData("DROP TABLE test_a.item")]
    [InlineData("TRUNCATE test_a.item")]
    [InlineData("CREATE TEMPORARY TABLE intruder (id int)")]
    public async Task PosApp_Ddl_IsDenied(string sql)
    {
        var database = await MigratedAsync(A);

        await AssertDeniedAsync(database, sql);
    }

    [Fact]
    public async Task PosApp_TableCreatedAfterMigrate_GetsGrants()
    {
        var database = await MigratedAsync(A);

        // No second migrate: only the default privileges can grant access.
        await database.AsOwnerAsync("CREATE TABLE test_a.later (id int GENERATED ALWAYS AS IDENTITY, name text)");

        await database.AsAppAsync("INSERT INTO test_a.later (name) VALUES ('x')");
        await database.AsAppAsync("DELETE FROM test_a.later");
    }

    [Theory]
    [InlineData("SELECT * FROM test_a.__ef_migrations_history")]
    [InlineData("DELETE FROM test_a.__ef_migrations_history")]
    public async Task PosApp_MigrationHistory_IsNotAccessible(string sql)
    {
        var database = await MigratedAsync(A);

        await AssertDeniedAsync(database, sql);
    }

    [Theory]
    [InlineData("UPDATE test_a.item SET id = id")]
    [InlineData("DELETE FROM test_a.item")]
    [InlineData("UPDATE test_a.later SET id = id")]
    [InlineData("DELETE FROM test_a.later")]
    public async Task PosApp_AppendOnlyModule_DeniesUpdateAndDelete(string sql)
    {
        var database = await TestDatabase.CreateAsync(postgres);
        await database.MigrateAsync(A);
        // Narrowing the privileges of a module that already had more must take effect.
        await database.MigrateAsync(ModuleMigration.For<ModuleADbContext>(TablePrivileges.AppendOnly));
        await database.AsOwnerAsync("CREATE TABLE test_a.later (id int)");

        await database.AsAppAsync(Insert);
        await AssertDeniedAsync(database, sql);
    }

    private async Task<TestDatabase> MigratedAsync(params ModuleMigration[] modules)
    {
        var database = await TestDatabase.CreateAsync(postgres);
        await database.MigrateAsync(modules);
        return database;
    }

    private static async Task AssertDeniedAsync(TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<PostgresException>(() => database.AsAppAsync(sql));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, exception.SqlState);
    }
}
