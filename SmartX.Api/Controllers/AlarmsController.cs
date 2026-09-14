using Microsoft.AspNetCore.Mvc;
using SmartX.Application.DTOs;
using SmartX.Application.Services;

namespace SmartX.Api.Controllers
{
    [ApiController]
    [Route("api/alarms")]
    public class AlarmsController(IAlarmEvaluationService alarmEvaluator) : ControllerBase
    {
        [HttpGet("flood-status")]
        public ActionResult<AlarmFloodStatusDto> GetFloodStatus() =>
            Ok(alarmEvaluator.GetFloodStatus());
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//