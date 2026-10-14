using System.Numerics;
using Microsoft.Extensions.Options;
using SmartX.Application.DTOs;
using SmartX.Application.Options;
using SmartX.Domain.Entities;

namespace SmartX.Application.Services
{
    public interface IReadingAnalysisService
    {
        SpikeAnalysisResult AnalyseMoisture(SensorReading<float> current);
        SpikeAnalysisResult AnalysePower(SensorReading<int> current);
        AggregatePowerLoadDto GetAggregatePowerLoad();
    }

    /// <summary>
    /// Uses the SensorReading&lt;T&gt; operators on the live ingestion path:
    /// '-' for the delta between consecutive readings, '>' to compare it to the limit,
    /// '+' to aggregate the latest load across all power meters.
    /// Registered as a singleton because it remembers the last reading per device.
    /// </summary>
    public class ReadingAnalysisService(IOptions<AlarmThresholdOptions> options) : IReadingAnalysisService
    {
        private readonly AlarmThresholdOptions _t = options.Value;
        private readonly Dictionary<string, SensorReading<float>> _lastMoisture = new();
        private readonly Dictionary<string, SensorReading<int>> _lastPower = new();
        private readonly Lock _lock = new();

        public SpikeAnalysisResult AnalyseMoisture(SensorReading<float> current)
        {
            lock (_lock) return Analyse(_lastMoisture, current, _t.MoistureSpikeDelta);
        }

        public SpikeAnalysisResult AnalysePower(SensorReading<int> current)
        {
            lock (_lock) return Analyse(_lastPower, current, _t.WattageSpikeDelta);
        }

        public AggregatePowerLoadDto GetAggregatePowerLoad()
        {
            lock (_lock)
            {
                if (_lastPower.Count == 0)
                    return new AggregatePowerLoadDto(0, 0, DateTime.UtcNow);

                SensorReading<int>? total = null;
                foreach (var reading in _lastPower.Values)
                    total = total is null ? reading : total.Value + reading; // overloaded +

                return new AggregatePowerLoadDto(_lastPower.Count, total!.Value.Value, total.Value.Timestamp);
            }
        }

        // One generic implementation serves float moisture and int wattage.
        private static SpikeAnalysisResult Analyse<T>(
            Dictionary<string, SensorReading<T>> lastByDevice,
            SensorReading<T> current,
            T spikeLimit) where T : struct, INumber<T>
        {
            bool hadPrevious = lastByDevice.TryGetValue(current.DeviceMac, out var previous);
            lastByDevice[current.DeviceMac] = current;
            if (!hadPrevious) return SpikeAnalysisResult.None;

            SensorReading<T> delta = current - previous;                       // overloaded -
            var limit = new SensorReading<T>("limit", spikeLimit, current.Timestamp);
            bool isSpike = delta.Abs() > limit;                                // overloaded >

            return new SpikeAnalysisResult(isSpike, double.CreateChecked(delta.Value));
        }
    }
}