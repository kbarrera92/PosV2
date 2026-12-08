using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Pos.Kernel.Results;
using Pos.Persistence;
using Pos.Persistence.Migrations;

namespace Pos.Integration.Tests.Persistence;

public class DbSessionTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ExecuteAsync_TwoContexts_CommitsBoth()
    {
        var (database, provider) = await ArrangeAsync();
        await using var _ = provider;
        await using var scope = provider.CreateAsyncScope();

        var result = await scope.ServiceProvider.GetRequiredService<DbSession>()
            .ExecuteAsync(ct => InsertBothAsync(scope.ServiceProvider, Result.Success(), ct), Token);

        Assert.True(result.IsSuccess);
        Assert.Equal((1L, 1L), await CountAsync(database));
    }

    [Fact]
    public async Task ExecuteAsync_FailureResult_RollsBackBoth()
    {
        var (database, provider) = await ArrangeAsync();
        await using var _ = provider;
        await using var scope = provider.CreateAsyncScope();

        var result = await scope.ServiceProvider.GetRequiredService<DbSession>()
            .ExecuteAsync(ct => InsertBothAsync(scope.ServiceProvider, Result.Failure(new Error("test.rejected")), ct), Token);

        Assert.Equal("test.rejected", result.Error.Code);
        Assert.Equal((0L, 0L), await CountAsync(database));
        Assert.Empty(scope.ServiceProvider.GetRequiredService<ModuleADbContext>().ChangeTracker.Entries());
    }

    [Fact]
    public async Task ExecuteAsync_Exception_RollsBackBothAndRethrows()
    {
        var (database, provider) = await ArrangeAsync();
        await using var _ = provider;
        await using var scope = provider.CreateAsyncScope();
        var session = scope.ServiceProvider.GetRequiredService<DbSession>();

        await Assert.ThrowsAsync<TimeoutException>(() => session.ExecuteAsync<Result>(
            async ct =>
            {
                await InsertBothAsync(scope.ServiceProvider, Result.Success(), ct);
                throw new TimeoutException();
            },
            Token));

        Assert.Equal((0L, 0L), await CountAsync(database));
    }

    [Fact]
    public async Task ExecuteAsync_ValueResult_ReturnsValueAndCommits()
    {
        var (database, provider) = await ArrangeAsync();
        await using var _ = provider;
        await using var scope = provider.CreateAsyncScope();

        var result = await scope.ServiceProvider.GetRequiredService<DbSession>().ExecuteAsync(
            async ct =>
            {
                await InsertBothAsync(scope.ServiceProvider, Result.Success(), ct);
                return Result.Success(7);
            },
            Token);

        Assert.Equal(7, result.Value);
        Assert.Equal((1L, 1L), await CountAsync(database));
    }

    [Fact]
    public async Task ExecuteAsync_Nested_Throws()
    {
        var (_, provider) = await ArrangeAsync();
        await using var __ = provider;
        await using var scope = provider.CreateAsyncScope();
        var session = scope.ServiceProvider.GetRequiredService<DbSession>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => session.ExecuteAsync(
            ct => session.ExecuteAsync(_ => Task.FromResult(Result.Success()), ct),
            Token));
    }

    [Fact]
    public async Task ExecuteAsync_SecondOperationInSameScope_Commits()
    {
        var (database, provider) = await ArrangeAsync();
        await using var _ = provider;
        await using var scope = provider.CreateAsyncScope();
        var session = scope.ServiceProvider.GetRequiredService<DbSession>();

        await session.ExecuteAsync(ct => InsertBothAsync(scope.ServiceProvider, Result.Failure(new Error("test.rejected")), ct), Token);
        await session.ExecuteAsync(ct => InsertBothAsync(scope.ServiceProvider, Result.Success(), ct), Token);

        Assert.Equal((1L, 1L), await CountAsync(database));
    }

    [Fact]
    public async Task ExecuteAsync_SwallowedSqlError_ThrowsInsteadOfReportingSuccess()
    {
        var (database, provider) = await ArrangeAsync();
        await using var _ = provider;
        await using var scope = provider.CreateAsyncScope();
        var session = scope.ServiceProvider.GetRequiredService<DbSession>();

        // PostgreSQL turns the COMMIT of an aborted transaction into a silent rollback.
        var exception = await Assert.ThrowsAsync<PostgresException>(() => session.ExecuteAsync<Result>(
            async ct =>
            {
                await InsertBothAsync(scope.ServiceProvider, Result.Success(), ct);
                var context = scope.ServiceProvider.GetRequiredService<ModuleADbContext>();
                await Assert.ThrowsAsync<PostgresException>(() => context.Database.ExecuteSqlRawAsync("SELECT 1 / 0", ct));
                return Result.Success();
            },
            Token));

        Assert.Equal(PostgresErrorCodes.InFailedSqlTransaction, exception.SqlState);
        Assert.Equal((0L, 0L), await CountAsync(database));
    }

    [Fact]
    public async Task ExecuteAsync_UnsavedChanges_ThrowsAndDiscardsThem()
    {
        var (database, provider) = await ArrangeAsync();
        await using var _ = provider;
        await using var scope = provider.CreateAsyncScope();
        var session = scope.ServiceProvider.GetRequiredService<DbSession>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => session.ExecuteAsync<Result>(
            ct =>
            {
                scope.ServiceProvider.GetRequiredService<ModuleADbContext>().Items.Add(new ItemA { Id = Guid.CreateVersion7() });
                return Task.FromResult(Result.Success());
            },
            Token));
        await session.ExecuteAsync(ct => InsertBothAsync(scope.ServiceProvider, Result.Success(), ct), Token);

        Assert.Equal((1L, 1L), await CountAsync(database));
    }

    [Fact]
    public async Task ModuleContexts_SameSession_ShareConnectionAndTransaction()
    {
        var (_, provider) = await ArrangeAsync();
        await using var __ = provider;
        await using var scope = provider.CreateAsyncScope();
        var seen = new List<string>();

        // One context exists before the transaction and the other is created inside it.
        var first = scope.ServiceProvider.GetRequiredService<ModuleADbContext>();

        await scope.ServiceProvider.GetRequiredService<DbSession>().ExecuteAsync(
            async ct =>
            {
                var second = scope.ServiceProvider.GetRequiredService<ModuleBDbContext>();
                seen.Add(await IdentityOfAsync(first, ct));
                seen.Add(await IdentityOfAsync(second, ct));
                return Result.Success();
            },
            Token);

        Assert.Equal(seen[0], seen[1]);
    }

    private static async Task<string> IdentityOfAsync(DbContext context, CancellationToken cancellationToken) =>
        (await context.Database
            .SqlQueryRaw<string>("SELECT pg_backend_pid() || ':' || txid_current() AS \"Value\"")
            .ToListAsync(cancellationToken))[0];

    private static async Task<Result> InsertBothAsync(IServiceProvider services, Result outcome, CancellationToken cancellationToken)
    {
        var a = services.GetRequiredService<ModuleADbContext>();
        var item = new ItemA { Id = Guid.CreateVersion7() };
        a.Items.Add(item);
        await a.SaveChangesAsync(cancellationToken);

        var b = services.GetRequiredService<ModuleBDbContext>();
        b.Items.Add(new ItemB { Id = Guid.CreateVersion7(), ItemAId = item.Id });
        await b.SaveChangesAsync(cancellationToken);

        return outcome;
    }

    private static async Task<(long A, long B)> CountAsync(TestDatabase database) => (
        await database.ScalarAsync<long>("SELECT count(*) FROM test_a.item"),
        await database.ScalarAsync<long>("SELECT count(*) FROM test_b.item"));

    private async Task<(TestDatabase Database, ServiceProvider Provider)> ArrangeAsync()
    {
        var database = await TestDatabase.CreateAsync(postgres);
        await database.MigrateAsync(ModuleMigration.For<ModuleADbContext>(), ModuleMigration.For<ModuleBDbContext>());

        var provider = new ServiceCollection()
            .AddPosPersistence(database.AppConnectionString)
            .AddModuleDbContext<ModuleADbContext>()
            .AddModuleDbContext<ModuleBDbContext>()
            .BuildServiceProvider(validateScopes: true);

        return (database, provider);
    }
}
