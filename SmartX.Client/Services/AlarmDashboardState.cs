using SmartX.Client.Models;

namespace SmartX.Client.Services;

public record ActivityEntry(DateTime Time, string Source, TelemetryIngestResult Result);

// Owns the Alarm Dashboard data, activity log and polling timer. Scoped, so in Blazor WASM it lives
// for the whole browser session and the log survives leaving and re-entering the page.
public sealed class AlarmDashboardState(SmartXApiClient api) : IDisposable
{
    private const int MaxLogEntries = 50;

    public event Action? Changed;

    public AlarmFloodStatus? Status { get; private set; }
    public AggregatePowerLoad? Aggregate { get; private set; }

    // Newest first, capped so a long session cannot grow without limit.
    public List<ActivityEntry> ActivityLog { get; } = [];
    public bool ConnectionLost { get; private set; }

    private System.Threading.Timer? _timer;
    private bool _refreshing;

    // Idempotent: calling it again after returning to the page does nothing.
    public void StartPolling()
    {
        if (_timer is not null) return;
        _timer = new System.Threading.Timer(async _ => await RefreshAsync(), null,
            TimeSpan.Zero, TimeSpan.FromSeconds(3));
    }

    public void StopPolling()
    {
        _timer?.Dispose();
        _timer = null;
    }

    public async Task RefreshAsync()
    {
        if (_refreshing) return;
        _refreshing = true;
        try
        {
            var status = api.GetFloodStatusAsync();
            var aggregate = api.GetAggregatePowerLoadAsync();
            await Task.WhenAll(status, aggregate);

            Status = await status;
            Aggregate = await aggregate;
            ConnectionLost = false;
        }
        catch (Exception)
        {
            // Broad on purpose: this runs from a timer callback, where an unhandled exception
            // would take the app down. Old data stays and the page shows a connection banner.
            ConnectionLost = true;
        }
        finally
        {
            _refreshing = false;
            Changed?.Invoke();
        }
    }

    // Test devices are chosen by category (the registry takes Category from each packet):
    // Environmental = 003/006/009/012/015, Power = 001/004/007/010/013.
    public Task SendNormalMoistureAsync() =>
        SendAsync("Moisture (normal)", () =>
            api.IngestMoistureAsync(new MoistureBatchRequest("ESP32-006", [45f, 50f, 48f])));

    public Task SendWarningMoistureAsync() =>
        SendAsync("Moisture (warning)", () =>
            api.IngestMoistureAsync(new MoistureBatchRequest("ESP32-015", [28f, 25f, 30f])));

    public Task SendCriticalMoistureAsync() =>
        SendAsync("Moisture (critical)", () =>
            api.IngestMoistureAsync(new MoistureBatchRequest("ESP32-006", [12f, 8f, 15f])));

    // Critical power readings raise the share of criticals in the flood window.
    public Task SendCriticalPowerAsync() =>
        SendAsync("Power (repeated spikes)", () =>
            api.IngestPowerAsync(new PowerBatchRequest("ESP32-004", [2200, 2300, 2150, 2400, 2250])));

    // A large jump under the warning ceiling triggers only the rate-of-change alarm
    // (the overloaded - and > operators). The first reading may also count as a spike
    // because the seeded baseline for this device is far above 300 W.
    public Task SendPowerJumpAsync() =>
        SendAsync("Power (sudden jump)", () =>
            api.IngestPowerAsync(new PowerBatchRequest("ESP32-010", [300, 320, 1100])));

    private async Task SendAsync(string source, Func<Task<TelemetryIngestResult?>> send)
    {
        try
        {
            var result = await send();
            if (result is not null)
            {
                ActivityLog.Insert(0, new ActivityEntry(DateTime.Now, source, result));
                if (ActivityLog.Count > MaxLogEntries)
                    ActivityLog.RemoveAt(ActivityLog.Count - 1);
            }
        }
        catch (Exception)
        {
            ConnectionLost = true;
        }

        // RefreshAsync raises Changed. If a poll is already running, that poll raises it.
        await RefreshAsync();
    }

    public void Dispose() => StopPolling();
}