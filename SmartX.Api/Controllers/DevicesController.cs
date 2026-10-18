using Microsoft.AspNetCore.Mvc;
using SmartX.Application.DTOs;
using SmartX.Application.Interfaces;

namespace SmartX.Api.Controllers;

[ApiController]
[Route("api/devices")]
public class DevicesController : ControllerBase
{
    private readonly ILiveDeviceRegistry _registry;

    public DevicesController(ILiveDeviceRegistry registry) => _registry = registry;

    // Already sorted by time (SortedDictionary), so the client can plot it directly.
    [HttpGet("{mac}/timeline")]
    public ActionResult<IReadOnlyList<TimelinePointDto>> Timeline(string mac) =>
        Ok(_registry.GetTimeline(mac).Select(p => new TimelinePointDto(p.Timestamp, p.Value)).ToList());
}