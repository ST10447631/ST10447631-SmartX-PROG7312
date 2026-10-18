using SmartX.Client.Models;

namespace SmartX.Client.Services;

// Owns all Command Stream data, UI state and the polling timer. Registered as scoped,
// which in Blazor WASM means one instance for the whole browser session, so the page
// can be left and re-entered without losing anything.
public sealed class CommandStreamState(SmartXApiClient api) : IDisposable
{
    // Components subscribe to this and call StateHasChanged via InvokeAsync.
    public event Action? Changed;

    // Data from the API (kept when a poll fails, so the screen never blanks out).
    public List<DeviceSummary> Devices { get; private set; } = [];
    public List<Suggestion> Suggestions { get; private set; } = [];
    public List<CommandRecordItem> History { get; private set; } = [];
    public Dictionary<string, ActuatorState> ActuatorStates { get; private set; } = [];
    public Structures? Structures { get; private set; }
    public List<TimelinePoint> Timeline { get; private set; } = [];

    // UI state that must survive navigation.
    public string SearchTerm { get; set; } = "";
    public SensorCategory? CategoryFilter { get; set; }
    public bool ActiveErrorsOnly { get; set; }
    public string? SelectedDevice { get; private set; }

    // Feedback and connection state for the loading / error / success UI states.
    public string? LastMessage { get; private set; }
    public bool LastMessageIsError { get; private set; }
    public bool ConnectionLost { get; private set; }
    public bool HasLoaded { get; private set; }
    public DateTime? LastUpdated { get; private set; }

    private System.Threading.Timer? _timer;
    private bool _refreshing;

    // Idempotent: calling it again after returning to the page does nothing.
    public void StartPolling()
    {
        if (_timer is not null) return;
        // First refresh immediately, then every 3 s (same cadence as the alarm dashboard).
        _timer = new System.Threading.Timer(async _ => await RefreshAsync(), null,
            TimeSpan.Zero, TimeSpan.FromSeconds(3));
    }

    // Stops network traffic when the page is left. The data stays in this object.
    public void StopPolling()
    {
        _timer?.Dispose();
        _timer = null;
    }

    // Polling and filter changes: never recorded as a search.
    public Task RefreshAsync() => RefreshCoreAsync(recordSearch: false);

    // The user pressed Search: this one is recorded as a prediction event.
    public Task SubmitSearchAsync() => RefreshCoreAsync(recordSearch: true);

    public async Task SelectDeviceAsync(string? deviceMac)
    {
        SelectedDevice = deviceMac;
        Timeline = [];
        await RunAsync(async () =>
        {
            if (deviceMac is not null)
                Timeline = await api.GetTimelineAsync(deviceMac);
        });
    }

    public Task IssueCommandAsync(string deviceMac, ActuatorState state) =>
        RunAsync(async () =>
        {
            var result = await api.IssueCommandAsync(new IssueCommandRequest(deviceMac, state));
            SetMessage(result?.Message ?? "No response from the API.", result?.Success != true);
            await RefreshCoreAsync(recordSearch: false);
        });

    public Task UndoAsync() =>
        RunAsync(async () =>
        {
            var result = await api.UndoCommandAsync();
            SetMessage(result?.Message ?? "No response from the API.", result?.Success != true);
            await RefreshCoreAsync(recordSearch: false);
        });

    // Executes a Suggested Action. The event key format is defined by the API's prediction engine:
    // "search:{term}" or "command:{mac}:{state}".
    public async Task ApplySuggestionAsync(Suggestion suggestion)
    {
        var parts = suggestion.EventKey.Split(':', 3);

        if (parts[0] == "search")
        {
            SearchTerm = suggestion.EventKey["search:".Length..];
            await SubmitSearchAsync();
        }
        else if (parts[0] == "command" && parts.Length == 3
                 && Enum.TryParse<ActuatorState>(parts[2], out var state))
        {
            await IssueCommandAsync(parts[1], state);
        }
    }

    // Demo: a critical moisture batch on ESP32-002. Press twice to show the HashSet blocking the duplicate.
    public Task FireCriticalSpikeAsync() =>
        RunAsync(async () =>
        {
            await api.IngestMoistureAsync(new MoistureBatchRequest("ESP32-002", [12f, 8f, 15f]));
            SetMessage("Critical moisture sent to ESP32-002.", false);
            await RefreshCoreAsync(recordSearch: false);
        });

    // Demo: a normal batch on the same device clears the active error, so the next critical re-arms the set.
    public Task FireRecoveryAsync() =>
        RunAsync(async () =>
        {
            await api.IngestMoistureAsync(new MoistureBatchRequest("ESP32-002", [45f, 50f, 48f]));
            SetMessage("Normal moisture sent to ESP32-002.", false);
            await RefreshCoreAsync(recordSearch: false);
        });

    private async Task RefreshCoreAsync(bool recordSearch)
    {
        // A poll is skipped if the previous one is still running, but an explicit search
        // is never dropped, otherwise a user's search could silently go unrecorded.
        if (_refreshing && !recordSearch) return;
        _refreshing = true;

        try
        {
            var request = new DeviceSearchRequest(
                string.IsNullOrWhiteSpace(SearchTerm) ? null : SearchTerm.Trim(),
                CategoryFilter, ActiveErrorsOnly, recordSearch);

            // Fire all requests together so one refresh costs one round trip, not six.
            var devices = api.SearchDevicesAsync(request);
            var suggestions = api.GetSuggestionsAsync();
            var history = api.GetCommandHistoryAsync();
            var states = api.GetActuatorStatesAsync();
            var structures = api.GetStructuresAsync();
            var timeline = SelectedDevice is null
                ? Task.FromResult(Timeline)
                : api.GetTimelineAsync(SelectedDevice);

            await Task.WhenAll(devices, suggestions, history, states, structures, timeline);

            Devices = await devices;
            Suggestions = await suggestions;
            History = await history;
            ActuatorStates = await states;
            Structures = await structures;
            Timeline = await timeline;

            ConnectionLost = false;
            HasLoaded = true;
            LastUpdated = DateTime.Now;
        }
        catch (Exception)
        {
            // Broad on purpose: this runs from a timer callback, where an unhandled exception
            // would take the whole app down. Old data stays on screen and the UI shows "connection lost".
            ConnectionLost = true;
        }
        finally
        {
            _refreshing = false;
            Changed?.Invoke();
        }
    }

    // Wraps user-triggered actions with the same failure handling as polling.
    private async Task RunAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception)
        {
            ConnectionLost = true;
            SetMessage("Could not reach the API.", true);
        }
        Changed?.Invoke();
    }

    private void SetMessage(string message, bool isError)
    {
        LastMessage = message;
        LastMessageIsError = isError;
    }

    public void Dispose() => StopPolling();
}