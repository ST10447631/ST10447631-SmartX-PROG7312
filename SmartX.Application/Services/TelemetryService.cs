using SmartX.Application.DTOs;
using SmartX.Application.Interfaces;
using SmartX.Domain.Entities;
using SmartX.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace SmartX.Application.Services
{
    public interface ITelemetryService
    {
        TelemetryIngestResultDto IngestMoistureBatch(MoistureBatchRequestDto dto);
        TelemetryIngestResultDto IngestPowerBatch(PowerBatchRequestDto dto);
        TelemetryIngestResultDto IngestValveBatch(ValveBatchRequestDto dto);
    }

    public class TelemetryService(
        ITelemetryRepository telemetryRepo,
        IAlarmEvaluationService alarmEvaluator,
        IReadingAnalysisService readingAnalysis,
        ITelemetryPipeline pipeline) : ITelemetryService
    {
        public TelemetryIngestResultDto IngestMoistureBatch(MoistureBatchRequestDto dto)
        {
            // Raw batch preserved jagged array
            telemetryRepo.AddRawBatch(dto.Readings);

            int warnings = 0, criticals = 0, spikes = 0;
            AlarmFloodStatusDto flood = alarmEvaluator.GetFloodStatus();

            foreach (float reading in dto.Readings)
            {
                AlertSeverity severity = alarmEvaluator.EvaluateMoisture(reading);

                // Rate-of-change check (uses the overloaded - and > operators).
                // A sudden jump escalates a reading that looks normal in absolute terms.
                var spike = readingAnalysis.AnalyseMoisture(
                    new SensorReading<float>(dto.DeviceMac, reading, DateTime.UtcNow));
                if (spike.IsSpike)
                {
                    spikes++;
                    if (severity == AlertSeverity.Info) severity = AlertSeverity.Warning;
                }

                var packet = new TelemetryPacket<float>
                {
                    DeviceMac = dto.DeviceMac,
                    Value = reading,
                    Severity = severity
                };
                telemetryRepo.AddPacket(packet);

                // Hand the classified reading to the pipeline. Criticals go to the
                // PriorityQueue and bypass the normal FIFO queue.
                pipeline.Enqueue(new PipelineItem(
                    dto.DeviceMac, SensorCategory.Environmental, reading, DateTime.UtcNow, severity));

                if (severity == AlertSeverity.Warning) warnings++;
                if (severity == AlertSeverity.Critical) criticals++;

                // Only real alerts are shown to not flood.
                if (severity != AlertSeverity.Info)
                    flood = alarmEvaluator.RegisterAndCheckFlood(severity);
            }

            return new TelemetryIngestResultDto(dto.Readings.Length, warnings, criticals, flood, spikes);
        }

        public TelemetryIngestResultDto IngestPowerBatch(PowerBatchRequestDto dto)
        {
            telemetryRepo.AddRawBatch(dto.Readings.Select(r => (float)r).ToArray());

            int warnings = 0, criticals = 0, spikes = 0;
            AlarmFloodStatusDto flood = alarmEvaluator.GetFloodStatus();

            foreach (int reading in dto.Readings)
            {
                AlertSeverity severity = alarmEvaluator.EvaluateWattage(reading);

                var spike = readingAnalysis.AnalysePower(
                    new SensorReading<int>(dto.DeviceMac, reading, DateTime.UtcNow));
                if (spike.IsSpike)
                {
                    spikes++;
                    if (severity == AlertSeverity.Info) severity = AlertSeverity.Warning;
                }

                var packet = new TelemetryPacket<int>
                {
                    DeviceMac = dto.DeviceMac,
                    Value = reading,
                    Severity = severity
                };
                telemetryRepo.AddPacket(packet);

                // int converts to double implicitly, so no cast is needed.
                pipeline.Enqueue(new PipelineItem(
                    dto.DeviceMac, SensorCategory.PowerConsumption, reading, DateTime.UtcNow, severity));

                if (severity == AlertSeverity.Warning) warnings++;
                if (severity == AlertSeverity.Critical) criticals++;

                if (severity != AlertSeverity.Info)
                    flood = alarmEvaluator.RegisterAndCheckFlood(severity);
            }

            return new TelemetryIngestResultDto(dto.Readings.Length, warnings, criticals, flood, spikes);
        }

        public TelemetryIngestResultDto IngestValveBatch(ValveBatchRequestDto dto)
        {

            telemetryRepo.AddRawBatch(dto.Readings.Select(r => r ? 1f : 0f).ToArray());

            foreach (bool reading in dto.Readings)
            {
                telemetryRepo.AddPacket(new TelemetryPacket<bool>
                {
                    DeviceMac = dto.DeviceMac,
                    Value = reading,
                    Severity = AlertSeverity.Info
                });

                // Valve state becomes 1 or 0 so it fits the shared double Value.
                pipeline.Enqueue(new PipelineItem(
                    dto.DeviceMac, SensorCategory.Actuator, reading ? 1 : 0, DateTime.UtcNow, AlertSeverity.Info));
            }

            return new TelemetryIngestResultDto(dto.Readings.Length, 0, 0, alarmEvaluator.GetFloodStatus());
        }
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//