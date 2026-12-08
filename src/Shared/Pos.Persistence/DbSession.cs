using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Pos.Kernel.Results;

namespace Pos.Persistence;

/// <summary>
/// The one connection and transaction that all module contexts of a scope share, so that the
/// effect of an operation across modules is committed as a whole (design doc 02, section 3).
/// </summary>
public sealed class DbSession(NpgsqlDataSource dataSource) : IAsyncDisposable, IDisposable
{
    private readonly List<DbContext> _contexts = [];
    private NpgsqlConnection? _connection;
    private NpgsqlTransaction? _transaction;
    private bool _executing;

    private NpgsqlConnection Connection => _connection ??= dataSource.CreateConnection();

    /// <summary>
    /// Runs <paramref name="operation"/> in one transaction: committed if it succeeds, rolled
    /// back if it returns a failure or throws. The operation saves its own changes: succeeding
    /// with unsaved ones, or after a failed statement, throws. Module
    /// contracts called from inside join this transaction and must not call this method again.
    /// </summary>
    public async Task<TResult> ExecuteAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken)
        where TResult : Result
    {
        if (_executing)
        {
            throw new InvalidOperationException("An operation is already running in this session.");
        }

        _executing = true;
        var committed = false;
        try
        {
            await BeginAsync(cancellationToken);
            var result = await operation(cancellationToken);

            if (result.IsSuccess)
            {
                await CommitAsync(cancellationToken);
                committed = true;
            }

            return result;
        }
        finally
        {
            await EndAsync(committed);
            _executing = false;
        }
    }

    internal TContext CreateContext<TContext>(IServiceProvider services)
        where TContext : ModuleDbContext, IModuleSchema
    {
        var options = ModuleDbContextOptions.Create<TContext>(Connection)
            .UseApplicationServiceProvider(services)
            .Options;
        var context = ActivatorUtilities.CreateInstance<TContext>(services, options);

        if (_transaction is not null)
        {
            context.Database.UseTransaction(_transaction);
        }

        _contexts.Add(context);
        return context;
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }
    }

    public void Dispose() => _connection?.Dispose();

    private async Task BeginAsync(CancellationToken cancellationToken)
    {
        if (Connection.State != System.Data.ConnectionState.Open)
        {
            await Connection.OpenAsync(cancellationToken);
        }

        _transaction = await Connection.BeginTransactionAsync(cancellationToken);

        foreach (var context in _contexts)
        {
            await context.Database.UseTransactionAsync(_transaction, cancellationToken);
        }
    }

    private async Task CommitAsync(CancellationToken cancellationToken)
    {
        if (_contexts.Any(context => context.ChangeTracker.HasChanges()))
        {
            throw new InvalidOperationException("The operation succeeded with unsaved changes.");
        }

        // PostgreSQL answers the COMMIT of an aborted transaction with a silent rollback,
        // but any other statement fails.
        await using (var probe = new NpgsqlCommand("SELECT 1", Connection, _transaction))
        {
            await probe.ExecuteNonQueryAsync(cancellationToken);
        }

        // A COMMIT cancelled half way would leave the caller not knowing whether it happened.
        cancellationToken.ThrowIfCancellationRequested();
        await _transaction!.CommitAsync(CancellationToken.None);
    }

    // Disposing an uncommitted transaction rolls it back.
    private async Task EndAsync(bool committed)
    {
        foreach (var context in _contexts)
        {
            await context.Database.UseTransactionAsync(null);

            // After a rollback the tracked entities no longer match the database.
            if (!committed)
            {
                context.ChangeTracker.Clear();
            }
        }

        if (_transaction is not null)
        {
            await _transaction.DisposeAsync();
            _transaction = null;
        }

        if (_connection is not null)
        {
            await _connection.CloseAsync();
        }
    }
}
