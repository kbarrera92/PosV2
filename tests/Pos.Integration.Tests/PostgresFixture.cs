using System.Text.RegularExpressions;
using Testcontainers.PostgreSql;

namespace Pos.Integration.Tests;

/// <summary>A disposable PostgreSQL server using the image declared in <c>compose.yaml</c>.</summary>
public sealed partial class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(ReadImage()).Build();

    public string ConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync() => await _container.StartAsync(TestContext.Current.CancellationToken);

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    private static string ReadImage()
    {
        var compose = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "compose.yaml"));
        var match = ImageLine().Match(compose);

        return match.Success
            ? match.Groups[1].Value
            : throw new InvalidOperationException("compose.yaml does not declare a postgres image.");
    }

    [GeneratedRegex(@"^\s*image:\s*(postgres:\S+)", RegexOptions.Multiline)]
    private static partial Regex ImageLine();
}
