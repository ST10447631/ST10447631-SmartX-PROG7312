namespace SmartX.Application.DTOs
{
    public record SpikeAnalysisResult(bool IsSpike, double Delta)
    {
        // First reading from a device has no previous value to compare against.
        public static readonly SpikeAnalysisResult None = new(false, 0);
    }

    public record AggregatePowerLoadDto(int DeviceCount, int TotalWatts, DateTime AsOf);
}