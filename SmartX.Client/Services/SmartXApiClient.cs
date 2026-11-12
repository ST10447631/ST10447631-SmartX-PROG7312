using SmartX.Client.Models;
using System.Net.Http.Json;
using System.Globalization;

namespace SmartX.Client.Services
{
    public class SmartXApiClient(HttpClient http)
    {
        public async Task<List<SensorResponse>> GetSensorsAsync() =>
            await http.GetFromJsonAsync<List<SensorResponse>>("api/sensors") ?? [];

        public async Task<(bool Success, SensorResponse? Sensor, string? Error)> RegisterSensorAsync(SensorRegistrationRequest request)
        {
            var response = await http.PostAsJsonAsync("api/sensors", request);
            if (response.IsSuccessStatusCode)
                return (true, await response.Content.ReadFromJsonAsync<SensorResponse>(), null);

            string error = await response.Content.ReadAsStringAsync();
            return (false, null, error);
        }

        public async Task<(bool Success, string? Error)> AttachFileAsync(string deviceMac, MultipartFormDataContent content)
        {
            var response = await http.PostAsync($"api/sensors/{deviceMac}/files", content);
            return response.IsSuccessStatusCode ? (true, null) : (false, await response.Content.ReadAsStringAsync());
        }

        // Builds the download link from the HttpClient base address, so it works wherever the API is hosted.
        public string GetFileUrl(string deviceMac, string fileName) =>
            new Uri(http.BaseAddress!, $"api/sensors/{Uri.EscapeDataString(deviceMac)}/files/{Uri.EscapeDataString(fileName)}").ToString();
        public async Task<TelemetryIngestResult?> IngestMoistureAsync(MoistureBatchRequest request) =>
            await (await http.PostAsJsonAsync("api/telemetry/moisture", request)).Content.ReadFromJsonAsync<TelemetryIngestResult>();

        public async Task<TelemetryIngestResult?> IngestPowerAsync(PowerBatchRequest request) =>
            await (await http.PostAsJsonAsync("api/telemetry/power", request)).Content.ReadFromJsonAsync<TelemetryIngestResult>();

        public async Task<TelemetryIngestResult?> IngestValveAsync(ValveBatchRequest request) =>
            await (await http.PostAsJsonAsync("api/telemetry/valve", request)).Content.ReadFromJsonAsync<TelemetryIngestResult>();

        public async Task<AlarmFloodStatus?> GetFloodStatusAsync() =>
            await http.GetFromJsonAsync<AlarmFloodStatus>("api/alarms/flood-status");

        public async Task<AggregatePowerLoad?> GetAggregatePowerLoadAsync() =>
            await http.GetFromJsonAsync<AggregatePowerLoad>("api/telemetry/power/aggregate");

        // Commands: a rejected command (e.g. "already On") comes back as 400 but still carries
        // a CommandResult body, so read the body whatever the status instead of throwing.
        public async Task<CommandResult?> IssueCommandAsync(IssueCommandRequest request) =>
            await (await http.PostAsJsonAsync("api/commands", request)).Content.ReadFromJsonAsync<CommandResult>();

        public async Task<CommandResult?> UndoCommandAsync() =>
            await (await http.PostAsync("api/commands/undo", null)).Content.ReadFromJsonAsync<CommandResult>();

        public async Task<List<CommandRecordItem>> GetCommandHistoryAsync() =>
            await http.GetFromJsonAsync<List<CommandRecordItem>>("api/commands/history") ?? [];

        public async Task<Dictionary<string, ActuatorState>> GetActuatorStatesAsync() =>
            await http.GetFromJsonAsync<Dictionary<string, ActuatorState>>("api/commands/states") ?? [];

        public async Task<List<Suggestion>> GetSuggestionsAsync() =>
            await http.GetFromJsonAsync<List<Suggestion>>("api/insights/suggestions?max=8") ?? [];

        // Same call a device makes as a keep-alive. 204 on success, 404 if the MAC is unknown.
        public async Task<bool> SendHeartbeatAsync(string deviceMac) =>
            (await http.PostAsync($"api/devices/{Uri.EscapeDataString(deviceMac)}/heartbeat", null)).IsSuccessStatusCode;

        // Unlike the command calls, a failed search is a real error, so EnsureSuccessStatusCode throws.
        public async Task<List<DeviceSummary>> SearchDevicesAsync(DeviceSearchRequest request)
        {
            var response = await http.PostAsJsonAsync("api/insights/search", request);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<List<DeviceSummary>>() ?? [];
        }

        public async Task<List<TimelinePoint>> GetTimelineAsync(string deviceMac) =>
            await http.GetFromJsonAsync<List<TimelinePoint>>($"api/devices/{Uri.EscapeDataString(deviceMac)}/timeline") ?? [];

        public async Task<Structures?> GetStructuresAsync() =>
            await http.GetFromJsonAsync<Structures>("api/diagnostics/structures");


        // ---- Part 3: topology ----
        public async Task<TopologyResponse?> GetTopologyAsync() =>
            await http.GetFromJsonAsync<TopologyResponse>("api/topology");

        public async Task<RerouteResponse?> GetReroutesAsync() =>
            await http.GetFromJsonAsync<RerouteResponse>("api/topology/reroutes");

        // Subnet is optional: null or empty returns every subnet.
        public async Task<ConnectedResponse?> GetConnectedAsync(string? subnet)
        {
            string url = string.IsNullOrWhiteSpace(subnet)
                ? "api/topology/connected"
                : $"api/topology/connected?subnet={Uri.EscapeDataString(subnet)}";
            return await http.GetFromJsonAsync<ConnectedResponse>(url);
        }

        // An unknown MAC is a 404 with a { message } body, so return the message instead of throwing.
        public async Task<(RouteResponse? Route, string? Error)> GetRouteAsync(string deviceMac)
        {
            var response = await http.GetAsync($"api/topology/route/{Uri.EscapeDataString(deviceMac)}");
            if (response.IsSuccessStatusCode)
                return (await response.Content.ReadFromJsonAsync<RouteResponse>(), null);

            var error = await response.Content.ReadFromJsonAsync<ApiError>();
            return (null, error?.Message ?? "Route lookup failed.");
        }

        // Demo control: silence stops the keep-alive heartbeat for a node, unsilence restores it.
        public async Task<bool> SetSilencedAsync(string deviceMac, bool silenced)
        {
            string action = silenced ? "silence" : "unsilence";
            var response = await http.PostAsync($"api/demo/{action}/{Uri.EscapeDataString(deviceMac)}", null);
            return response.IsSuccessStatusCode;
        }

        public async Task<SilencedResponse?> GetSilencedAsync() =>
            await http.GetFromJsonAsync<SilencedResponse>("api/demo/silenced");

        // ---- Part 3: history ----
        // from/to are sent as UTC with a trailing Z. A 400 (from > to) or 404 (unknown MAC)
        // carries a { message } body, which is returned as the error.
        public async Task<(HistoryQueryResult? Result, string? Error)> GetHistoryAsync(
            string deviceMac, DateTime fromUtc, DateTime toUtc, int limit, bool newestFirst)
        {
            const string format = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";
            string from = fromUtc.ToUniversalTime().ToString(format, CultureInfo.InvariantCulture);
            string to = toUtc.ToUniversalTime().ToString(format, CultureInfo.InvariantCulture);
            string url = $"api/history/{Uri.EscapeDataString(deviceMac)}" +
                         $"?from={Uri.EscapeDataString(from)}&to={Uri.EscapeDataString(to)}" +
                         $"&limit={limit}&newestFirst={(newestFirst ? "true" : "false")}";

            var response = await http.GetAsync(url);
            if (response.IsSuccessStatusCode)
                return (await response.Content.ReadFromJsonAsync<HistoryQueryResult>(), null);

            var error = await response.Content.ReadFromJsonAsync<ApiError>();
            return (null, error?.Message ?? "History query failed.");
        }

        public async Task<HistoryStoreStats?> GetHistoryStatsAsync() =>
            await http.GetFromJsonAsync<HistoryStoreStats>("api/history/stats");
    }
}
