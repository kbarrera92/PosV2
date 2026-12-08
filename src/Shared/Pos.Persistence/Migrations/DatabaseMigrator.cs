using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Pos.Persistence.Migrations;

/// <summary>
/// Applies the module migrations with the owner role and leaves the application role with data
/// access only (decision D165). Safe to run any number of times.
/// </summary>
public static class DatabaseMigrator
{
    public const string AppRole = "pos_app";

    public static async Task MigrateAsync(
        string ownerConnectionString,
        string appPassword,
        IReadOnlyList<ModuleMigration> modules,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(appPassword);

        await using var connection = new NpgsqlConnection(ownerConnectionString);
        await connection.OpenAsync(cancellationToken);

        await EnsureAppRoleAsync(connection, appPassword, cancellationToken);

        // Every role may create temporary tables by default, which is also DDL.
        var database = new NpgsqlCommandBuilder().QuoteIdentifier(connection.Database);
        await ExecuteAsync(connection, $"REVOKE TEMPORARY ON DATABASE {database} FROM PUBLIC", cancellationToken);

        foreach (var module in modules)
        {
            await using (var context = module.CreateContext(connection))
            {
                await context.Database.MigrateAsync(cancellationToken);
            }

            await GrantAsync(connection, module, cancellationToken);

            if (module.AfterGrantSql is { } sql)
            {
                await ExecuteAsync(connection, sql, cancellationToken);
            }
        }
    }

    private static async Task EnsureAppRoleAsync(
        NpgsqlConnection connection,
        string password,
        CancellationToken cancellationToken)
    {
        var exists = await ScalarAsync<bool>(
            connection, $"SELECT EXISTS (SELECT FROM pg_roles WHERE rolname = '{AppRole}')", cancellationToken);

        var template = exists
            ? $"ALTER ROLE {AppRole} LOGIN PASSWORD %L"
            : $"CREATE ROLE {AppRole} LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS PASSWORD %L";

        // Role statements take no parameters: the server quotes the password with format('%L').
        await using var quote = new NpgsqlCommand("SELECT format($1, $2)", connection)
        {
            Parameters = { new() { Value = template }, new() { Value = password } },
        };
        var statement = (string)(await quote.ExecuteScalarAsync(cancellationToken))!;
        await ExecuteAsync(connection, statement, cancellationToken);

        var isPrivileged = await ScalarAsync<bool>(
            connection,
            "SELECT rolsuper OR rolcreatedb OR rolcreaterole OR rolreplication OR rolbypassrls " +
            "OR EXISTS (SELECT FROM pg_auth_members WHERE member = pg_roles.oid) " +
            $"FROM pg_roles WHERE rolname = '{AppRole}'",
            cancellationToken);

        if (isPrivileged)
        {
            throw new InvalidOperationException($"The role {AppRole} has administrative rights or belongs to another role; remove them first.");
        }
    }

    // Revoke before granting, so that narrowing a module's privileges takes effect. The default
    // privileges cover tables created later, by a migration or by a function of the owner.
    private static async Task GrantAsync(
        NpgsqlConnection connection,
        ModuleMigration module,
        CancellationToken cancellationToken)
    {
        var builder = new NpgsqlCommandBuilder();
        var schema = builder.QuoteIdentifier(module.Schema);
        var history = $"{schema}.{builder.QuoteIdentifier(ModuleDbContextOptions.MigrationsHistoryTable)}";
        var privileges = ToSql(module.Privileges);

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await ExecuteAsync(
            connection,
            $"""
            GRANT USAGE ON SCHEMA {schema} TO {AppRole};
            REVOKE ALL ON ALL TABLES IN SCHEMA {schema} FROM {AppRole};
            GRANT {privileges} ON ALL TABLES IN SCHEMA {schema} TO {AppRole};
            GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA {schema} TO {AppRole};
            ALTER DEFAULT PRIVILEGES IN SCHEMA {schema} REVOKE ALL ON TABLES FROM {AppRole};
            ALTER DEFAULT PRIVILEGES IN SCHEMA {schema} GRANT {privileges} ON TABLES TO {AppRole};
            ALTER DEFAULT PRIVILEGES IN SCHEMA {schema} GRANT USAGE, SELECT ON SEQUENCES TO {AppRole};
            REVOKE ALL ON TABLE {history} FROM {AppRole};
            """,
            cancellationToken);

        foreach (var (name, own) in module.TablePrivileges)
        {
            var table = $"{schema}.{builder.QuoteIdentifier(name)}";
            await ExecuteAsync(
                connection,
                $"REVOKE ALL ON TABLE {table} FROM {AppRole}; GRANT {ToSql(own)} ON TABLE {table} TO {AppRole}",
                cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private static string ToSql(TablePrivileges privileges) => string.Join(", ", Enum.GetValues<TablePrivileges>()
        .Where(p => int.IsPow2((int)p) && privileges.HasFlag(p))
        .Select(p => p.ToString().ToUpperInvariant()));

    private static async Task ExecuteAsync(NpgsqlConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<T> ScalarAsync<T>(NpgsqlConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        return (T)(await command.ExecuteScalarAsync(cancellationToken))!;
    }
}
