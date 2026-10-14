namespace SmartX.Client.Models
{
    public enum SensorCategory { Environmental, PowerConsumption, Actuator }
    public enum AlertSeverity { Info = 0, Warning = 1, Critical = 2 }

    public class SensorRegistrationRequest
    {
        public string DeviceMac { get; set; } = string.Empty;
        public string ZoneId { get; set; } = string.Empty;
        public string? ParentZoneId { get; set; }
        public SensorCategory Category { get; set; } = SensorCategory.Environmental;
    }
    public record SensorResponse(string DeviceMac, string ZoneId, SensorCategory Category, bool ZoneChainValid, List<string> AttachedFiles);

    public record MoistureBatchRequest(string DeviceMac, float[] Readings);
    public record PowerBatchRequest(string DeviceMac, int[] Readings);
    public record ValveBatchRequest(string DeviceMac, bool[] Readings);

    public record AlarmFloodStatus(int AlertsInWindow, int CriticalCount, double CriticalPercentage, bool IsFlooding, bool CriticalCapExceeded);
    public record TelemetryIngestResult(int PacketsIngested, int WarningCount, int CriticalCount, AlarmFloodStatus FloodStatus, int SpikeCount = 0);
    public record AggregatePowerLoad(int DeviceCount, int TotalWatts, DateTime AsOf);

    public record ApiError(string Message);
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//
