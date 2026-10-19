using SmartX.Client.Models;
using System.Net.Http.Json;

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
    }
}
