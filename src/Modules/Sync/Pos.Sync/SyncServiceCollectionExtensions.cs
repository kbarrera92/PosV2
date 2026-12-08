using Microsoft.Extensions.DependencyInjection;
using Pos.Persistence;
using Pos.Sync.Contracts;

namespace Pos.Sync;

public static class SyncServiceCollectionExtensions
{
    /// <summary>Needs persistence, a <see cref="TimeProvider"/> and an id generator.</summary>
    public static IServiceCollection AddSyncModule(this IServiceCollection services) =>
        services
            .AddModuleDbContext<SyncDbContext>()
            .AddScoped<IOutbox, Outbox>()
            .AddScoped<OutboxDispatcher>()
            .AddHostedService<OutboxDispatcherService>();
}
