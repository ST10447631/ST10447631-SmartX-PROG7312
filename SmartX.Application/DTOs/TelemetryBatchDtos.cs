using System;
using System.Collections.Generic;
using System.Text;

namespace SmartX.Application.DTOs
{
    public record MoistureBatchRequestDto(string DeviceMac, float[] Readings);
    public record PowerBatchRequestDto(string DeviceMac, int[] Readings);
    public record ValveBatchRequestDto(string DeviceMac, bool[] Readings);

    public record TelemetryIngestResultDto(
        int PacketsIngested,
        int WarningCount,
        int CriticalCount,
        AlarmFloodStatusDto FloodStatus,
        int SpikeCount = 0);
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//