using Npgsql;

namespace Pos.Integration.Tests;

public class PostgresSmokeTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    [Fact]
    public async Task ServerVersion_ComposeImage_IsPostgres18()
    {
        var version = await ScalarAsync<int>("SELECT current_setting('server_version_num')::int");

        Assert.InRange(version, 180000, 189999);
    }

    [Fact]
    public async Task UuidV7_NativeFunction_ReturnsVersion7()
    {
        var id = await ScalarAsync<Guid>("SELECT uuidv7()");

        Assert.Equal(7, id.Version);
    }

    private async Task<T> ScalarAsync<T>(string sql)
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dataSource = NpgsqlDataSource.Create(postgres.ConnectionString);
        await using var command = dataSource.CreateCommand(sql);

        return (T)(await command.ExecuteScalarAsync(cancellationToken))!;
    }
}
