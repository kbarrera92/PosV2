using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Pos.Audit;
using Pos.Audit.Contracts;
using Pos.Integration.Tests.Persistence;
using Pos.Kernel.Ids;
using Pos.Kernel.Nodes;
using Pos.Kernel.Results;
using Pos.Kernel.Time;
using Pos.Persistence;
using Pos.Persistence.Migrations;
using Pos.Server.Persistence;

namespace Pos.Integration.Tests.Audit;

internal sealed class FakeNode : INodeContext
{
    public Guid NodeId { get; set; } = new("0197a000-0000-7000-8000-00000000000a");

    public ValueTask<NodeIdentity> GetAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult(new NodeIdentity(NodeId, BusinessTimeZone.Parse("America/Guatemala").Value));
}

internal sealed class CapturedLog : ILoggerProvider, ILogger
{
    public ConcurrentQueue<(LogLevel Level, string Message)> Entries { get; } = new();

    public ILogger CreateLogger(string categoryName) => this;

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter) => Entries.Enqueue((logLevel, formatter(state, exception)));

    public void Dispose()
    {
    }
}

/// <summary>A migrated database with the Audit module and test module A, wired as in the server.</summary>
internal sealed class AuditHarness(TestDatabase database, ServiceProvider provider, CapturedLog log)
    : IAsyncDisposable
{
    // 03:00 UTC is still the previous day in Guatemala.
    public static readonly DateTimeOffset Now = new(2026, 3, 4, 3, 0, 0, TimeSpan.Zero);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public TestDatabase Database => database;

    public CapturedLog Log => log;

    public IEnumerable<IHostedService> HostedServices => provider.GetServices<IHostedService>();

    public async Task<AuditVerification> VerifyAsync()
    {
        await using var scope = CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IAuditVerifier>().VerifyAsync(Token);
    }

    public FakeTimeProvider Clock => (FakeTimeProvider)provider.GetRequiredService<TimeProvider>();

    public FakeNode Node => (FakeNode)provider.GetRequiredService<INodeContext>();

    public static async Task<AuditHarness> CreateAsync(PostgresFixture postgres)
    {
        var database = await TestDatabase.CreateAsync(postgres);
        await database.MigrateAsync([ModuleMigration.For<ModuleADbContext>(), .. ModuleOrder.Modules]);

        var log = new CapturedLog();
        var provider = new ServiceCollection()
            .AddSingleton<TimeProvider>(new FakeTimeProvider(Now))
            .AddLogging(logging => logging.AddProvider(log))
            .AddSingleton<IIdGenerator, UuidV7Generator>()
            .AddSingleton<INodeContext, FakeNode>()
            .AddPosPersistence(database.AppConnectionString)
            .AddModuleDbContext<ModuleADbContext>()
            .AddAuditModule()
            .BuildServiceProvider(validateScopes: true);

        return new AuditHarness(database, provider, log);
    }

    public AsyncServiceScope CreateScope() => provider.CreateAsyncScope();

    public async Task WriteAsync(AuditRecord record, Result? outcome = null)
    {
        await using var scope = CreateScope();
        await scope.ServiceProvider.GetRequiredService<DbSession>().ExecuteAsync(
            async ct =>
            {
                await scope.ServiceProvider.GetRequiredService<IAuditWriter>().WriteAsync(record, ct);
                return outcome ?? Result.Success();
            },
            Token);
    }

    public async Task<List<AuditEntry>> ReadAsync()
    {
        await using var scope = CreateScope();
        return await scope.ServiceProvider.GetRequiredService<AuditDbContext>().Entries
            .AsNoTracking()
            .OrderBy(e => e.NodeId).ThenBy(e => e.Seq)
            .ToListAsync(Token);
    }

    public ValueTask DisposeAsync() => provider.DisposeAsync();
}
