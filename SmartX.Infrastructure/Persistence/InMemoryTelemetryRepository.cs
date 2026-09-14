using SmartX.Application.Interfaces;
using SmartX.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace SmartX.Infrastructure.Persistence
{
    public class InMemoryTelemetryRepository : ITelemetryRepository
    {
        // Jagged array: 
        private float[][] _rawBatches = [];

        private readonly List<TelemetryPacket<float>> _floatPackets = [];
        private readonly List<TelemetryPacket<int>> _intPackets = [];
        private readonly List<TelemetryPacket<bool>> _boolPackets = [];
        private readonly Lock _lock = new();

        public void AddRawBatch(float[] batch)
        {
            lock (_lock)
            {
                // Grow the jagged array by one row per batch (append semantics)
                var updated = new float[_rawBatches.Length + 1][];
                Array.Copy(_rawBatches, updated, _rawBatches.Length);
                updated[^1] = batch;
                _rawBatches = updated;
            }
        }

        public float[][] GetRawBatches() => _rawBatches;

        public void AddPacket<T>(TelemetryPacket<T> packet) where T : struct
        {
            lock (_lock)
            {
                switch (packet)
                {
                    case TelemetryPacket<float> f: _floatPackets.Add(f); break;
                    case TelemetryPacket<int> i: _intPackets.Add(i); break;
                    case TelemetryPacket<bool> b: _boolPackets.Add(b); break;
                    default:
                        throw new NotSupportedException(
                        $"Telemetry type {typeof(T).Name} is not supported.");
                }
            }
        }

        public IReadOnlyList<TelemetryPacket<float>> GetFloatPackets() => _floatPackets.AsReadOnly();
        public IReadOnlyList<TelemetryPacket<int>> GetIntPackets() => _intPackets.AsReadOnly();
        public IReadOnlyList<TelemetryPacket<bool>> GetBoolPackets() => _boolPackets.AsReadOnly();
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//