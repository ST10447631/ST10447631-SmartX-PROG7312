using Microsoft.AspNetCore.Mvc;
using SmartX.Application.Interfaces;

namespace SmartX.Api.Controllers;

// Thin on purpose: the graph work lives in MeshRoutingService.
[ApiController]
[Route("api/topology")]
public class TopologyController : ControllerBase
{
    private readonly IMeshRoutingService _routing;

    public TopologyController(IMeshRoutingService routing)
    {
        _routing = routing;
    }

    [HttpGet]
    public IActionResult GetTopology() => Ok(_routing.GetTopology());

    [HttpGet("route/{deviceMac}")]
    public IActionResult GetRoute(string deviceMac)
    {
        var route = _routing.GetRoute(deviceMac.ToUpperInvariant());
        return route is null
            ? NotFound(new { message = $"'{deviceMac}' is not in the mesh." })
            : Ok(route);
    }

    [HttpGet("reroutes")]
    public IActionResult GetReroutes() => Ok(_routing.GetReroutes());

    [HttpGet("connected")]
    public IActionResult GetConnected([FromQuery] string? subnet)
    {
        var result = _routing.GetConnected(subnet);
        return result is null
            ? BadRequest(new { message = "Unknown subnet. Use A, B or C." })
            : Ok(result);
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//