using SmartX.Client.Models;

namespace SmartX.Client.Services;

// Scoped = one instance per browser session in Blazor WASM, so the selected node, the history
// range and the query results survive page navigation. The page only subscribes and renders.
public class TopologyState(SmartXApiClient api) : IDisposable
{
    public const string GatewayId = "SMARTX-GW-01";
    public const int HistoryPageSize = 25;

    // The API caps a range query at 10,000 items. A whole week for one sensor is about 10,100,
    // so the oldest few are trimmed and the page says so (Truncated).
    private const int HistoryLimit = 10000;

    private CancellationTokenSource? _cts;

    public event Action? Changed;

    // ---- data from the API ----
    public TopologyResponse? Topology { get; private set; }
    public RerouteResponse? Reroutes { get; private set; }
    public ConnectedResponse? Connected { get; private set; }
    public List<string> Silenced { get; private set; } = [];
    public RouteResponse? Route { get; private set; }
    public string? RouteError { get; private set; }

    // ---- UI state ----
    public string? SelectedMac { get; private set; }
    public string RouteInput { get; set; } = "";
    public string SubnetFilter { get; set; } = "";
    public string? LastMessage { get; private set; }
    public bool LastMessageIsError { get; private set; }
    public bool ConnectionLost { get; private set; }
    public DateTime? LastUpdated { get; private set; }

    // ---- history log ----
    // Preset is one of: yesterday, hour, day, week, custom.
    public string HistoryPreset { get; private set; } = "yesterday";
    // The custom inputs hold LOCAL wall-clock time (what the user types in the page).
    public DateTime CustomFrom { get; set; } = DateTime.Now.AddHours(-1);
    public DateTime CustomTo { get; set; } = DateTime.Now;
    public bool NewestFirst { get; set; } = false;
    public HistoryQueryResult? HistoryResult { get; private set; }
    public string? HistoryError { get; private set; }
    public bool HistoryLoading { get; private set; }
    public DateTime HistoryFromUtc { get; private set; }
    public DateTime HistoryToUtc { get; private set; }
    public int HistoryPage { get; private set; }

    public int HistoryRows => HistoryResult?.Items.Count ?? 0;
    public int HistoryPageCount =>
        Math.Max(1, (int)Math.Ceiling(HistoryRows / (double)HistoryPageSize));

    // ---- polling ----
    // Idempotent: a second call while the loop runs does nothing.
    public void StartPolling()
    {
        if (_cts is not null) return;
        _cts = new CancellationTokenSource();
        _ = PollLoopAsync(_cts.Token);
    }

    // Stops the timer only. The data stays here so the page is filled when you come back.
    public void StopPolling()
    {
        _cts?.Cancel();
        _cts = null;
    }

    private async Task PollLoopAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(3));
        try
        {
            await RefreshAsync();
            while (await timer.WaitForNextTickAsync(token))
                await RefreshAsync();
        }
        catch (OperationCanceledException)
        {
            // Normal: the page was left.
        }
    }

    // Topology data only. The history query is never polled, it runs when the user asks.
    public async Task RefreshAsync()
    {
        string? selected = SelectedMac;
        try
        {
            var topologyTask = api.GetTopologyAsync();
            var reroutesTask = api.GetReroutesAsync();
            var connectedTask = api.GetConnectedAsync(SubnetFilter);
            var silencedTask = api.GetSilencedAsync();
            var routeTask = selected is null
                ? Task.FromResult<(RouteResponse? Route, string? Error)>((null, null))
                : api.GetRouteAsync(selected);

            await Task.WhenAll(topologyTask, reroutesTask, connectedTask, silencedTask, routeTask);

            Topology = await topologyTask;
            Reroutes = await reroutesTask;
            Connected = await connectedTask;
            Silenced = (await silencedTask)?.Silenced ?? [];

            // Skip the route if the user picked another node while these calls were running.
            if (selected is not null && SelectedMac == selected)
            {
                var (route, error) = await routeTask;
                Route = route;
                RouteError = error;
            }

            ConnectionLost = false;
            LastUpdated = DateTime.Now;
        }
        catch (Exception)
        {
            ConnectionLost = true;
        }
        Changed?.Invoke();
    }

    // ---- selection and route ----
    public async Task SelectNodeAsync(string? input)
    {
        string mac = (input ?? "").Trim().ToUpperInvariant();
        if (mac.Length == 0)
        {
            ClearSelection();
            return;
        }

        try
        {
            var (route, error) = await api.GetRouteAsync(mac);
            if (route is null)
            {
                // Unknown MAC: show the API's message and drop the old selection.
                SelectedMac = null;
                Route = null;
                RouteError = error;
                HistoryResult = null;
                Changed?.Invoke();
                return;
            }

            SelectedMac = route.DeviceMac;
            RouteInput = route.DeviceMac;
            Route = route;
            RouteError = null;
            HistoryResult = null;
            HistoryError = null;
            ConnectionLost = false;
            Changed?.Invoke();
        }
        catch (Exception)
        {
            ConnectionLost = true;
            Changed?.Invoke();
            return;
        }

        // The log follows the selected sensor, using whichever range is chosen.
        await LoadHistoryAsync();
    }

    public void ClearSelection()
    {
        SelectedMac = null;
        Route = null;
        RouteError = null;
        RouteInput = "";
        HistoryResult = null;
        HistoryError = null;
        Changed?.Invoke();
    }

    // ---- demo controls ----
    public async Task SetSilencedAsync(bool silenced)
    {
        if (SelectedMac is null) return;
        string mac = SelectedMac;
        try
        {
            bool ok = await api.SetSilencedAsync(mac, silenced);
            if (!ok)
                SetMessage($"The API rejected the request for {mac}.", true);
            else if (silenced)
                SetMessage($"{mac} silenced. It shows as Down in about 20 to 25 seconds, then the mesh re-routes.", false);
            else
                SetMessage($"{mac} unsilenced. Its keep-alive resumes within about 5 seconds.", false);
        }
        catch (Exception)
        {
            ConnectionLost = true;
        }
        await RefreshAsync();
    }

    public async Task UnsilenceAllAsync()
    {
        try
        {
            foreach (string mac in Silenced.ToList())
                await api.SetSilencedAsync(mac, false);
            SetMessage("All nodes unsilenced. Their keep-alive resumes within about 5 seconds.", false);
        }
        catch (Exception)
        {
            ConnectionLost = true;
        }
        await RefreshAsync();
    }

    // Same call a real device makes. A silenced node reconnects at once and times out again
    // after about 20 seconds unless it is unsilenced.
    public async Task SendHeartbeatAsync()
    {
        if (SelectedMac is null) return;
        string mac = SelectedMac;
        try
        {
            bool ok = await api.SendHeartbeatAsync(mac);
            SetMessage(ok ? $"Heartbeat sent to {mac}." : $"Heartbeat to {mac} was rejected.", !ok);
        }
        catch (Exception)
        {
            ConnectionLost = true;
        }
        await RefreshAsync();
    }

    public void DismissMessage()
    {
        LastMessage = null;
        Changed?.Invoke();
    }

    private void SetMessage(string text, bool isError)
    {
        LastMessage = text;
        LastMessageIsError = isError;
    }

    // ---- history ----
    public async Task SetPresetAsync(string preset)
    {
        HistoryPreset = preset;
        // Custom waits for the Run query button, the others run straight away.
        if (preset == "custom")
            Changed?.Invoke();
        else
            await LoadHistoryAsync();
    }

    public async Task LoadHistoryAsync()
    {
        if (SelectedMac is null) return;
        string mac = SelectedMac;
        var (fromUtc, toUtc) = ResolveRange();

        HistoryLoading = true;
        HistoryError = null;
        Changed?.Invoke();

        try
        {
            var (result, error) = await api.GetHistoryAsync(mac, fromUtc, toUtc, HistoryLimit, NewestFirst);
            // Ignore the answer if another node was selected while the query ran.
            if (SelectedMac == mac)
            {
                HistoryResult = result;
                HistoryError = error;
                HistoryFromUtc = fromUtc;
                HistoryToUtc = toUtc;
                HistoryPage = 0;
            }
        }
        catch (Exception)
        {
            HistoryError = "Could not reach the API.";
        }

        HistoryLoading = false;
        Changed?.Invoke();
    }

    public void NextHistoryPage()
    {
        if (HistoryPage < HistoryPageCount - 1) HistoryPage++;
        Changed?.Invoke();
    }

    public void PreviousHistoryPage()
    {
        if (HistoryPage > 0) HistoryPage--;
        Changed?.Invoke();
    }

    // Every preset is worked out in UTC and converted once. The backfill is anchored to the UTC
    // day before the API started, so "yesterday" uses the UTC date: 12:00Z to 14:00Z is 14:00 to
    // 16:00 SAST. Only the custom range starts as local wall-clock time.
    private (DateTime FromUtc, DateTime ToUtc) ResolveRange()
    {
        DateTime nowUtc = DateTime.UtcNow;
        DateTime yesterdayUtc = nowUtc.Date.AddDays(-1);

        return HistoryPreset switch
        {
            "yesterday" => (yesterdayUtc.AddHours(12), yesterdayUtc.AddHours(14)),
            "hour" => (nowUtc.AddHours(-1), nowUtc),
            "day" => (nowUtc.AddHours(-24), nowUtc),
            "week" => (nowUtc.AddDays(-7), nowUtc),
            _ => (DateTime.SpecifyKind(CustomFrom, DateTimeKind.Local).ToUniversalTime(),
                  DateTime.SpecifyKind(CustomTo, DateTimeKind.Local).ToUniversalTime())
        };
    }

    public void Dispose() => StopPolling();
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//