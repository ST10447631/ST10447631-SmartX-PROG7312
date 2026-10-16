using SmartX.Application.Interfaces;
using SmartX.Domain.Entities;

namespace SmartX.Api.Workers;

// Drains the pipeline off the request thread. TryDequeue always returns a
// critical item first, so a critical that arrives behind a long backlog of
// normal readings is processed next. That is the priority bypass.
public class PipelineWorker(
    ITelemetryPipeline pipeline,
    ILiveDeviceRegistry registry,
    ILogger<PipelineWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            if (pipeline.TryDequeue(out PipelineItem? item))
            {
                Process(item);
                continue; // keep draining without sleeping
            }

            // Nothing queued: short sleep instead of a busy loop.
            try { await Task.Delay(25, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private void Process(PipelineItem item)
    {
        // One bad item must not kill the worker (an unhandled exception here
        // would stop the whole host).
        try
        {
            if (registry.Apply(item))
                logger.LogWarning("New active error on {Mac} (value {Value})", item.DeviceMac, item.Value);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to process pipeline item for {Mac}", item.DeviceMac);
        }
    }
}