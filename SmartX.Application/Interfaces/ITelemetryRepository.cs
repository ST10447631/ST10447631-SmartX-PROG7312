using System;
using System.Collections.Generic;
using System.Text;
using SmartX.Domain.Entities;

namespace SmartX.Application.Interfaces;

public interface ITelemetryRepository
{
    
    void AddRawBatch(float[] batch);
    float[][] GetRawBatches();

    void AddPacket<T>(TelemetryPacket<T> packet) where T : struct;
    IReadOnlyList<TelemetryPacket<float>> GetFloatPackets();
    IReadOnlyList<TelemetryPacket<int>> GetIntPackets();
    IReadOnlyList<TelemetryPacket<bool>> GetBoolPackets();
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//