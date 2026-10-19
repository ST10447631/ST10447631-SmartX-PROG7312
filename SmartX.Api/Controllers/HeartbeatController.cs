using Microsoft.AspNetCore.Mvc;
using SmartX.Application.Interfaces;

namespace SmartX.Api.Controllers;

[ApiController]
[Route("api/devices")]
public class HeartbeatController(ILiveDeviceRegistry registry) : ControllerBase
{
    // A device (or the simulator) pings this like an MQTT keep-alive. It is not telemetry,
    // so it never creates a reading and never clears an active error.
    [HttpPost("{mac}/heartbeat")]
    public IActionResult Heartbeat(string mac) =>
        registry.Heartbeat(mac) ? NoContent() : NotFound();
}