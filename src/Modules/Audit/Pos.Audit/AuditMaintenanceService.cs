using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Pos.Audit.Contracts;

namespace Pos.Audit;

/// <summary>Creates the missing partitions and verifies the chains, at start and then daily (D173).</summary>
internal sealed partial class AuditMaintenanceService(
    IServiceScopeFactory scopes,
    TimeProvider clock,
    ILogger<AuditMaintenanceService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromDays(1);

    private static readonly TimeSpan RetryInterval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var partitioned = await TryAsync(CreatePartitionsAsync, LogPartitionFailure, stoppingToken);
            var verified = await TryAsync(VerifyAsync, LogVerificationFailure, stoppingToken);

            await Task.Delay(partitioned && verified ? Interval : RetryInterval, clock, stoppingToken);
        }
    }

    // Each task on its own scope, so that the failure of one does not stop the other.
    private async Task<bool> TryAsync(
        Func<IServiceProvider, CancellationToken, Task> task,
        Action<Exception> logFailure,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await task(scope.ServiceProvider, cancellationToken);
            return true;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logFailure(exception);
            return false;
        }
    }

    private static Task CreatePartitionsAsync(IServiceProvider services, CancellationToken cancellationToken) =>
        services.GetRequiredService<AuditDbContext>().Database
            .ExecuteSqlRawAsync(AuditDbContext.EnsurePartitionsSql, cancellationToken);

    private async Task VerifyAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var verification = await services.GetRequiredService<IAuditVerifier>().VerifyAsync(cancellationToken);

        foreach (var broken in verification.Breaks)
        {
            LogBrokenChain(broken.NodeId, broken.Seq, broken.EntryId, broken.Fault);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "No se pudieron crear las particiones de auditoría.")]
    private partial void LogPartitionFailure(Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "No se pudo verificar la cadena de auditoría.")]
    private partial void LogVerificationFailure(Exception exception);

    [LoggerMessage(
        Level = LogLevel.Critical,
        Message = "Cadena de auditoría rota en el nodo {NodeId}, registro {Seq} ({EntryId}): {Fault}.")]
    private partial void LogBrokenChain(Guid nodeId, long seq, Guid entryId, ChainFault fault);
}
