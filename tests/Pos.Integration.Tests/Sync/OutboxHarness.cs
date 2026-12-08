using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using Pos.Integration.Tests.Persistence;
using Pos.Kernel.Ids;
using Pos.Kernel.Results;
using Pos.Persistence;
using Pos.Persistence.Migrations;
using Pos.Server.Persistence;
using Pos.Sync;
using Pos.Sync.Contracts;

namespace Pos.Integration.Tests.Sync;

public sealed record SampleEvent(Guid AggregateId, string Name, decimal Amount) : ISyncEvent
{
    public static string EventType => "sample";

    public static string AggregateType => "sample_aggregate";

    public static int SchemaVersion => 3;
}

/// <summary>A migrated database with the Sync module and test module A, wired as in the server.</summary>
internal sealed class OutboxHarness(TestDatabase database, ServiceProvider provider) : IAsyncDisposable
{
    public static readonly DateTimeOffset Now = new(2026, 3, 4, 5, 6, 7, TimeSpan.Zero);

    private readonly List<Func<Task>> _held = [];

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public TestDatabase Database => database;

    public static async Task<OutboxHarness> CreateAsync(PostgresFixture postgres)
    {
        var database = await TestDatabase.CreateAsync(postgres);
        await database.MigrateAsync([ModuleMigration.For<ModuleADbContext>(), .. ModuleOrder.Modules]);

        var clock = new FakeTimeProvider(Now);
        var provider = new ServiceCollection()
            .AddSingleton<TimeProvider>(clock)
            .AddLogging()
            .AddSingleton<IIdGenerator, UuidV7Generator>()
            .AddPosPersistence(database.AppConnectionString)
            .AddModuleDbContext<ModuleADbContext>()
            .AddSyncModule()
            .BuildServiceProvider(validateScopes: true);

        return new OutboxHarness(database, provider);
    }

    public FakeTimeProvider Clock => (FakeTimeProvider)provider.GetRequiredService<TimeProvider>();

    public IEnumerable<IHostedService> HostedServices => provider.GetServices<IHostedService>();

    public AsyncServiceScope CreateScope() => provider.CreateAsyncScope();

    /// <summary>Adds one event in its own scope and transaction.</summary>
    public async Task AddAsync(string name, Result? outcome = null)
    {
        await using var scope = CreateScope();
        await scope.ServiceProvider.GetRequiredService<DbSession>().ExecuteAsync(
            async ct =>
            {
                await AddAsync(scope.ServiceProvider, name, ct);
                return outcome ?? Result.Success();
            },
            Token);
    }

    /// <summary>
    /// Adds an event and keeps its transaction open until the returned function is called.
    /// </summary>
    public async Task<Func<Task>> AddAndHoldAsync(string name)
    {
        var written = new TaskCompletionSource();
        var release = new TaskCompletionSource();
        var scope = CreateScope();
        var running = scope.ServiceProvider.GetRequiredService<DbSession>().ExecuteAsync(
            async ct =>
            {
                await AddAsync(scope.ServiceProvider, name, ct);
                written.SetResult();
                await release.Task.WaitAsync(ct);
                return Result.Success();
            },
            Token);

        await await Task.WhenAny(written.Task, running);

        async Task ReleaseAsync()
        {
            if (release.TrySetResult())
            {
                await running;
                await scope.DisposeAsync();
            }
        }

        _held.Add(ReleaseAsync);
        return ReleaseAsync;
    }

    public async Task<int> DispatchAsync(int batchSize = 100)
    {
        await using var scope = CreateScope();
        return await scope.ServiceProvider.GetRequiredService<OutboxDispatcher>().DispatchAsync(batchSize, Token);
    }

    /// <summary>The numbered events as <c>seq:name</c>, in <c>node_seq</c> order.</summary>
    public Task<string> NumberedAsync() => database.ScalarAsync<string>(
        "SELECT coalesce(string_agg(node_seq || ':' || (payload ->> 'name'), ',' ORDER BY node_seq), '') " +
        "FROM sync.outbox WHERE node_seq IS NOT NULL");

    // A test that fails must not leave a transaction open: it would stall the other tests.
    public async ValueTask DisposeAsync()
    {
        foreach (var release in _held)
        {
            await release();
        }

        await provider.DisposeAsync();
    }

    public static Task AddAsync(IServiceProvider services, string name, CancellationToken cancellationToken) =>
        services.GetRequiredService<IOutbox>()
            .AddAsync(new SampleEvent(Guid.CreateVersion7(), name, 12.50m), null, cancellationToken);
}
