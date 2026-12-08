using Npgsql;
using Pos.Persistence.Migrations;

namespace Pos.Persistence;

/// <summary>
/// Builds the connection strings from the <c>POS_*</c> variables (decision D169). The running
/// server needs only the application password; <c>migrate</c> also needs the owner's.
/// </summary>
public static class DatabaseSettings
{
    public const string AppPasswordVariable = "POS_APP_PASSWORD";

    public static string AppConnectionString(Func<string, string?> read) =>
        Build(read, DatabaseMigrator.AppRole, AppPassword(read));

    public static string OwnerConnectionString(Func<string, string?> read)
    {
        var user = Optional(read, "POS_PG_USER", "pos");

        return user == DatabaseMigrator.AppRole
            ? throw new InvalidOperationException($"POS_PG_USER no puede ser {DatabaseMigrator.AppRole}.")
            : Build(read, user, Required(read, "POS_PG_PASSWORD"));
    }

    public static string AppPassword(Func<string, string?> read) => Required(read, AppPasswordVariable);

    private static string Build(Func<string, string?> read, string user, string password) =>
        new NpgsqlConnectionStringBuilder
        {
            Host = Optional(read, "POS_PG_HOST", "localhost"),
            Port = int.Parse(Optional(read, "POS_PG_PORT", "5432"), System.Globalization.CultureInfo.InvariantCulture),
            Database = Optional(read, "POS_PG_DB", "pos"),
            Username = user,
            Password = password,
        }.ConnectionString;

    private static string Optional(Func<string, string?> read, string name, string fallback) =>
        read(name) is { Length: > 0 } value ? value : fallback;

    private static string Required(Func<string, string?> read, string name) =>
        read(name) is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"Falta la variable {name}.");
}
