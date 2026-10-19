using Microsoft.AspNetCore.Mvc;
using SmartX.Application.DTOs;
using SmartX.Application.Interfaces;
using SmartX.Domain.Enums;

namespace SmartX.Api.Controllers;

[ApiController]
[Route("api/insights")]
public class InsightsController : ControllerBase
{
    private readonly IPredictionEngine _prediction;
    private readonly IDeviceSearchService _search;
    private readonly ICommandService _commands;

    public InsightsController(
        IPredictionEngine prediction, IDeviceSearchService search, ICommandService commands)
    {
        _prediction = prediction;
        _search = search;
        _commands = commands;
    }

    [HttpGet("suggestions")]
    public ActionResult<IReadOnlyList<SuggestionDto>> Suggestions([FromQuery] int max = 5)
    {
        max = Math.Clamp(max, 1, 10);

        // Ask the engine for its full list first. If it trimmed to "max" before the
        // filter ran, removing a no-op would leave the list shorter than asked for.
        var all = _prediction.GetSuggestions(10);

        var useful = all
            .Where(s => !IsNoOpCommand(s.EventKey))
            .Take(max)
            .ToList();

        return Ok(useful);
    }

    // A suggested command is pointless if the actuator is already in that state
    // (the command service would reject it as "already On/Off").
    // Event keys look like "command:ESP32-011:On".
    private bool IsNoOpCommand(string eventKey)
    {
        var parts = eventKey.Split(':', 3);
        if (parts[0] != "command" || parts.Length != 3) return false;
        if (!Enum.TryParse<ActuatorState>(parts[2], out var target)) return false;

        return _commands.GetState(parts[1]) == target;
    }

    // POST because a search is a recorded event (it changes learned history), not a pure read.
    [HttpPost("search")]
    public ActionResult<IReadOnlyList<DeviceSummaryDto>> Search([FromBody] DeviceSearchRequestDto request) =>
        Ok(_search.Search(request));
}