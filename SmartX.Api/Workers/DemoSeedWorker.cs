using SmartX.Application.DTOs;
using SmartX.Application.Interfaces;
using SmartX.Application.Services;
using SmartX.Domain.Enums;

namespace SmartX.Api.Workers;

// Seeds demo data once at startup by calling the same ITelemetryService the
// controllers call, so every reading travels the real path:
// TelemetryService -> Queue / PriorityQueue -> PipelineWorker -> registry.
// Nothing is written to the registry directly.
public class DemoSeedWorker(
    IServiceScopeFactory scopeFactory,
    ICommandService commands,
    ILiveDeviceRegistry registry,
    ISilencedDevices silenced,
    IConfiguration config,
    ILogger<DemoSeedWorker> logger) : BackgroundService
{
    private const int DeviceCount = 15;
    private const int Rounds = 12;
    private const int ReadingsPerBatch = 2;
    private const int BaselineReadingsPerDevice = Rounds * ReadingsPerBatch;

    // Which devices stay silent now lives in ISilencedDevices (it starts as ESP32-014), so the
    // Topology demo can silence or restore a relay while the API is running.
    private static readonly TimeSpan KeepAliveInterval = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Switch off with "DemoSeed": { "Enabled": false } or env DemoSeed__Enabled=false.
        if (!config.GetValue<bool>("DemoSeed:Enabled", true))
        {
            logger.LogInformation("Demo seeding disabled by configuration");
            return;
        }

        try
        {
            await RunAsync(stoppingToken);
            await KeepAliveAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // Host is shutting down.
        }
        catch (Exception ex)
        {
            // A failed seed must never stop the API from running.
            logger.LogError(ex, "Demo seeding failed");
        }
    }

    private async Task RunAsync(CancellationToken ct)
    {
        // Let PipelineWorker and Kestrel finish starting first.
        await Task.Delay(500, ct);

        // ITelemetryService is scoped, so it needs its own scope here.
        using var scope = scopeFactory.CreateScope();
        var telemetry = scope.ServiceProvider.GetRequiredService<ITelemetryService>();
        var rng = new Random(42); // fixed seed: same demo data on every start

        // Phase 1: normal baseline for all devices. Small delays spread the
        // timestamps so the timeline charts are not a single vertical line.
        for (int round = 0; round < Rounds; round++)
        {
            for (int i = 1; i <= DeviceCount; i++)
            {
                string mac = Mac(i);
                switch ((SensorCategory)(i % 3))
                {
                    case SensorCategory.Environmental:
                        telemetry.IngestMoistureBatch(
                            new MoistureBatchRequestDto(mac, MoistureReadings(i, rng)));
                        break;
                    case SensorCategory.PowerConsumption:
                        telemetry.IngestPowerBatch(
                            new PowerBatchRequestDto(mac, PowerReadings(i, rng)));
                        break;
                    default: // Actuator
                        // Final valve state matches the commands issued in phase 2:
                        // 005 and 008 end On, every other actuator ends Off.
                        bool endsOn = i is 5 or 8;
                        telemetry.IngestValveBatch(
                            new ValveBatchRequestDto(mac, [false, round == Rounds - 1 && endsOn]));
                        break;
                }
            }
            await Task.Delay(100, ct);
        }



        // The pipeline is asynchronous. Wait until the registry has applied
        // phase 1, otherwise the phase 3 anomalies could be processed before
        // (and then cleared by) the baseline readings.
        await WaitForBaselineAsync(TimeSpan.FromSeconds(10), ct);

        // Phase 2: command history. Issued while no errors are active, so the
        // prediction engine does not learn an "alert -> command" pattern that
        // never happened.
        commands.Issue(Mac(2), ActuatorState.On);
        commands.Issue(Mac(5), ActuatorState.On);
        commands.Issue(Mac(8), ActuatorState.On);
        commands.Issue(Mac(2), ActuatorState.Off);

        // Phase 3: anomalies, one reading each so only 3 alerts hit the flood window.
        telemetry.IngestMoistureBatch(new MoistureBatchRequestDto(Mac(9), [12f]));    // critical
        telemetry.IngestPowerBatch(new PowerBatchRequestDto(Mac(7), [2300]));         // critical
        telemetry.IngestMoistureBatch(new MoistureBatchRequestDto(Mac(12), [30f]));   // warning

        await WaitForActiveErrorsAsync(2, TimeSpan.FromSeconds(5), ct);

        logger.LogInformation(
            "Demo seed complete: {Devices} devices, {Errors} active errors",
            registry.GetAllDevices().Count, registry.GetActiveErrors().Count);
    }

    // After seeding, every device except SilentDevice keeps sending heartbeats. Without this
    // the whole table would time out. The same registry method backs POST api/devices/{mac}/heartbeat.
    // Switch off with "DemoSeed": { "KeepAlive": false } when the simulator provides the traffic.
    private async Task KeepAliveAsync(CancellationToken ct)
    {
        if (!config.GetValue<bool>("DemoSeed:KeepAlive", true)) return;

        using var timer = new PeriodicTimer(KeepAliveInterval);
        while (await timer.WaitForNextTickAsync(ct))
        {
            for (int i = 1; i <= DeviceCount; i++)
            {
                string mac = Mac(i);
                if (!silenced.IsSilenced(mac))
                    registry.Heartbeat(mac);
            }
        }
    }

    private static string Mac(int i) => $"ESP32-{i:D3}";

    // Base 52..65 with +/-3 jitter: stays above the warning threshold and
    // never produces a spike (delta limit is 25).
    private static float[] MoistureReadings(int i, Random rng)
    {
        double basis = 52 + (i * 3 % 14);
        var batch = new float[ReadingsPerBatch];
        for (int k = 0; k < batch.Length; k++)
            batch[k] = (float)Math.Round(basis + (rng.NextDouble() * 6 - 3), 1);
        return batch;
    }

    // Base 700..1190 with +/-80 jitter: below the 1500 warning threshold and
    // far from the 500 spike delta.
    private static int[] PowerReadings(int i, Random rng)
    {
        int basis = 700 + (i * 70 % 500);
        var batch = new int[ReadingsPerBatch];
        for (int k = 0; k < batch.Length; k++)
            batch[k] = basis + rng.Next(-80, 81);
        return batch;
    }

    private async Task WaitForBaselineAsync(TimeSpan timeout, CancellationToken ct)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            var devices = registry.GetAllDevices();
            if (devices.Count >= DeviceCount &&
                devices.All(d => d.ReadingCount >= BaselineReadingsPerDevice))
                return;
            await Task.Delay(50, ct);
        }
        logger.LogWarning("Baseline seed did not fully drain within {Timeout}", timeout);
    }

    private async Task WaitForActiveErrorsAsync(int expected, TimeSpan timeout, CancellationToken ct)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (registry.GetActiveErrors().Count >= expected) return;
            await Task.Delay(50, ct);
        }
    }
}