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
    }
}
