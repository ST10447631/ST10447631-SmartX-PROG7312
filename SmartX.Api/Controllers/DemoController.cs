using Microsoft.AspNetCore.Mvc;
using SmartX.Application.Interfaces;

namespace SmartX.Api.Controllers;

// Demo only: choose which devices the keep-alive stops heartbeating, so a relay can be failed
// on camera. It only has an effect while DemoSeed Enabled and KeepAlive are both true.
// A silenced node shows Down about 20-25 s later (20 s timeout, 5 s sweep).
[ApiController]
[Route("api/demo")]
public class DemoController : ControllerBase
{
    private readonly ISilencedDevices _silenced;
    private readonly ILiveDeviceRegistry _registry;

    public DemoController(ISilencedDevices silenced, ILiveDeviceRegistry registry)
    {
        _silenced = silenced;
        _registry = registry;
    }

    [HttpPost("silence/{deviceMac}")]
    public IActionResult Silence(string deviceMac)
    {
        deviceMac = deviceMac.ToUpperInvariant();
        if (_registry.GetDevice(deviceMac) is null)
            return NotFound(new { message = $"Unknown device '{deviceMac}'." });

        _silenced.Silence(deviceMac);
        return Ok(new { silenced = _silenced.GetAll() });
    }

    // The keep-alive resumes on its next tick (within 5 s) and the node reconnects.
    [HttpPost("unsilence/{deviceMac}")]
    public IActionResult Unsilence(string deviceMac)
    {
        deviceMac = deviceMac.ToUpperInvariant();
        if (_registry.GetDevice(deviceMac) is null)
            return NotFound(new { message = $"Unknown device '{deviceMac}'." });

        _silenced.Unsilence(deviceMac);
        return Ok(new { silenced = _silenced.GetAll() });
    }

    [HttpGet("silenced")]
    public IActionResult GetSilenced() => Ok(new { silenced = _silenced.GetAll() });
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//