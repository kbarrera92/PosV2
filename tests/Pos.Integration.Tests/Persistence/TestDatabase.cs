using Npgsql;
using Pos.Persistence.Migrations;

namespace Pos.Integration.Tests.Persistence;

/// <summary>A new, empty database per test, so tests do not depend on each other.</summary>
public sealed record TestDatabase(string OwnerConnectionString, string AppConnectionString)
{
    public const string AppPassword = "synthetic'app password";

    public static async Task<TestDatabase> CreateAsync(PostgresFixture postgres)
    {
        var name = $"test_{Guid.NewGuid():N}";
        await ExecuteAsync(postgres.ConnectionString, $"CREATE DATABASE {name}");

        var owner = new NpgsqlConnectionStringBuilder(postgres.ConnectionString) { Database = name };
        var app = new NpgsqlConnectionStringBuilder(owner.ConnectionString)
        {
            Username = DatabaseMigrator.AppRole,
            Password = AppPassword,
        };

        return new TestDatabase(owner.ConnectionString, app.ConnectionString);
    }

    public Task MigrateAsync(params ModuleMigration[] modules) => DatabaseMigrator.MigrateAsync(
        OwnerConnectionString, AppPassword, modules, TestContext.Current.CancellationToken);

    public Task AsOwnerAsync(string sql) => ExecuteAsync(OwnerConnectionString, sql);

    public Task AsAppAsync(string sql) => ExecuteAsync(AppConnectionString, sql);

    public async Task<T> ScalarAsync<T>(string sql)
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var connection = new NpgsqlConnection(OwnerConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);

        return (T)(await command.ExecuteScalarAsync(cancellationToken))!;
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
