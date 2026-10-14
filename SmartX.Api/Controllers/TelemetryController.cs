using Microsoft.AspNetCore.Mvc;
using SmartX.Application.DTOs;
using SmartX.Application.Services;

namespace SmartX.Api.Controllers
{
    [ApiController]
    [Route("api/telemetry")]
    public class TelemetryController(
        ITelemetryService telemetryService,
        IReadingAnalysisService readingAnalysis) : ControllerBase
    {

        [HttpPost("moisture")]
        public ActionResult<TelemetryIngestResultDto> IngestMoisture(MoistureBatchRequestDto dto)
        {
            if (dto.Readings.Length == 0)
                return BadRequest("Batch must contain at least one reading.");

            return Ok(telemetryService.IngestMoistureBatch(dto));
        }

        [HttpPost("power")]
        public ActionResult<TelemetryIngestResultDto> IngestPower(PowerBatchRequestDto dto)
        {
            if (dto.Readings.Length == 0)
                return BadRequest("Batch must contain at least one reading.");

            return Ok(telemetryService.IngestPowerBatch(dto));
        }

        [HttpPost("valve")]
        public ActionResult<TelemetryIngestResultDto> IngestValve(ValveBatchRequestDto dto)
        {
            if (dto.Readings.Length == 0)
                return BadRequest("Batch must contain at least one reading.");

            return Ok(telemetryService.IngestValveBatch(dto));
        }

        // Meter1 + Meter2 + ... aggregated with the overloaded + operator.
        [HttpGet("power/aggregate")]
        public ActionResult<AggregatePowerLoadDto> GetAggregatePowerLoad() =>
            Ok(readingAnalysis.GetAggregatePowerLoad());
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//