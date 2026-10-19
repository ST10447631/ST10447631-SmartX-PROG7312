using Microsoft.AspNetCore.Mvc;
using SmartX.Application.DTOs;
using SmartX.Application.Interfaces;

namespace SmartX.Api.Controllers;

[ApiController]
[Route("api/diagnostics")]
public class DiagnosticsController : ControllerBase
{
    private readonly ITelemetryPipeline _pipeline;
    private readonly ILiveDeviceRegistry _registry;
    private readonly ICommandService _commands;
    private readonly IPredictionEngine _prediction;

    public DiagnosticsController(ITelemetryPipeline pipeline, ILiveDeviceRegistry registry,
        ICommandService commands, IPredictionEngine prediction)
    {
        _pipeline = pipeline;
        _registry = registry;
        _commands = commands;
        _prediction = prediction;
    }

    // One snapshot of every data structure, for the dashboard's Structures panel and the video.
    [HttpGet("structures")]
    public ActionResult<StructuresDto> Structures() =>
        Ok(new StructuresDto(
            _pipeline.GetDepth(),
            _registry.GetStats(),
            _commands.GetStats(),
            _prediction.GetStats(),
            _registry.GetActiveErrors())),
            _registry.GetDisconnectedDevices();
}