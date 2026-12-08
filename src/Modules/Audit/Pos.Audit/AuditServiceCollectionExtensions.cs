using Microsoft.Extensions.DependencyInjection;
using Pos.Audit.Contracts;
using Pos.Persistence;

namespace Pos.Audit;

public static class AuditServiceCollectionExtensions
{
    /// <summary>
    /// Needs persistence, logging, a <see cref="TimeProvider"/>, an id generator and, to write, an
    /// <see cref="Pos.Kernel.Nodes.INodeContext"/>.
    /// </summary>
    public static IServiceCollection AddAuditModule(this IServiceCollection services) =>
        services
            .AddModuleDbContext<AuditDbContext>()
            // A factory, so the server can start before the Org module provides the node (T5).
            .AddScoped<IAuditWriter>(provider => ActivatorUtilities.CreateInstance<AuditWriter>(provider))
            .AddScoped<IAuditVerifier, AuditVerifier>()
            .AddHostedService<AuditMaintenanceService>();
}
