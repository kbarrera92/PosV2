using Npgsql;
using Pos.Persistence;

namespace Pos.Integration.Tests.Persistence;

public class DatabaseSettingsTests
{
    [Fact]
    public void App_OnlyAppPassword_UsesAppRoleAndDefaults()
    {
        var settings = Read(("POS_APP_PASSWORD", "synthetic"), ("POS_PG_PORT", ""));

        var connection = new NpgsqlConnectionStringBuilder(DatabaseSettings.AppConnectionString(settings));

        Assert.Equal("pos_app", connection.Username);
        Assert.Equal("synthetic", connection.Password);
        Assert.Equal(("localhost", 5432, "pos"), (connection.Host, connection.Port, connection.Database));
    }

    [Fact]
    public void Owner_AllVariables_UsesThem()
    {
        var settings = Read(
            ("POS_PG_HOST", "db"), ("POS_PG_PORT", "5433"), ("POS_PG_DB", "store"),
            ("POS_PG_USER", "owner"), ("POS_PG_PASSWORD", "synthetic"));

        var connection = new NpgsqlConnectionStringBuilder(DatabaseSettings.OwnerConnectionString(settings));

        Assert.Equal(("db", 5433, "store"), (connection.Host, connection.Port, connection.Database));
        Assert.Equal(("owner", "synthetic"), (connection.Username, connection.Password));
    }

    [Theory]
    [InlineData("POS_APP_PASSWORD")]
    [InlineData("POS_PG_PASSWORD")]
    public void ConnectionString_MissingPassword_NamesTheVariable(string variable)
    {
        var settings = Read();

        var exception = Assert.Throws<InvalidOperationException>(() => variable == "POS_APP_PASSWORD"
            ? DatabaseSettings.AppConnectionString(settings)
            : DatabaseSettings.OwnerConnectionString(settings));

        Assert.Contains(variable, exception.Message);
    }

    [Fact]
    public void Owner_SameAsAppRole_Throws()
    {
        var settings = Read(("POS_PG_USER", "pos_app"), ("POS_PG_PASSWORD", "synthetic"));

        Assert.Throws<InvalidOperationException>(() => DatabaseSettings.OwnerConnectionString(settings));
    }

    private static Func<string, string?> Read(params (string Name, string Value)[] variables) =>
        name => variables.FirstOrDefault(v => v.Name == name).Value;
}
