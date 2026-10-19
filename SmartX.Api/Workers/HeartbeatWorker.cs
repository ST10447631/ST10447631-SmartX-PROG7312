using Microsoft.Extensions.Options;
using SmartX.Application.Interfaces;
using SmartX.Application.Options;

namespace SmartX.Api.Workers;

// Periodically asks the registry which devices have gone quiet.
public class HeartbeatWorker(
    ILiveDeviceRegistry registry,
    IOptions<HeartbeatOptions> options,
    ILogger<HeartbeatWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        var timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(settings.ScanIntervalSeconds));

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    foreach (var mac in registry.SweepSilentDevices(DateTime.UtcNow, timeout))
                        logger.LogWarning("{Mac} stopped reporting and is now disconnected", mac);
                }
                catch (Exception ex)
                {
                    // One bad scan must not kill the monitor.
                    logger.LogError(ex, "Heartbeat sweep failed");
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Host is shutting down.
        }
    }
}