using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Pos.Persistence;

public static class PersistenceServiceCollectionExtensions
{
    public static IServiceCollection AddPosPersistence(this IServiceCollection services, string connectionString) =>
        services
            .AddSingleton(_ => NpgsqlDataSource.Create(connectionString))
            .AddScoped<DbSession>();

    /// <summary>Registers a module context on the shared connection of the scope.</summary>
    public static IServiceCollection AddModuleDbContext<TContext>(this IServiceCollection services)
        where TContext : ModuleDbContext, IModuleSchema =>
        services.AddScoped(provider => provider.GetRequiredService<DbSession>().CreateContext<TContext>(provider));
}
