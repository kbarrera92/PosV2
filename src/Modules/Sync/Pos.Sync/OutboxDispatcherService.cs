using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Pos.Sync;

/// <summary>Runs the dispatcher for as long as the server is up.</summary>
internal sealed partial class OutboxDispatcherService(
    IServiceScopeFactory scopes,
    TimeProvider clock,
    ILogger<OutboxDispatcherService> logger) : BackgroundService
{
    private const int BatchSize = 500;

    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    private static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var wait = Interval;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var dispatcher = scope.ServiceProvider.GetRequiredService<OutboxDispatcher>();

                if (await dispatcher.DispatchAsync(BatchSize, stoppingToken) == BatchSize)
                {
                    continue;
                }
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                LogFailure(exception);
                wait = RetryInterval;
            }

            await Task.Delay(wait, clock, stoppingToken);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "No se pudo numerar los eventos del outbox.")]
    private partial void LogFailure(Exception exception);
}
