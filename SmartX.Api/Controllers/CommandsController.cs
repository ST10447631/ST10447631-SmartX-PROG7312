using Microsoft.AspNetCore.Mvc;
using SmartX.Application.DTOs;
using SmartX.Application.Interfaces;

namespace SmartX.Api.Controllers;

[ApiController]
[Route("api/commands")]
public class CommandsController : ControllerBase
{
    private readonly ICommandService _commands;

    public CommandsController(ICommandService commands) => _commands = commands;

    [HttpPost]
    public ActionResult<CommandResultDto> Issue([FromBody] IssueCommandRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.DeviceMac))
            return BadRequest(new CommandResultDto(false, "DeviceMac is required.", null));

        var result = _commands.Issue(request.DeviceMac.Trim(), request.State);
        // A rejected no-op is a client-visible failure, not a server error.
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("undo")]
    public ActionResult<CommandResultDto> Undo()
    {
        var result = _commands.Undo();
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("history")]
    public ActionResult<IReadOnlyList<CommandRecordDto>> History() => Ok(_commands.GetHistory());

    [HttpGet("states")]
    public ActionResult<IReadOnlyDictionary<string, Domain.Enums.ActuatorState>> States() =>
        Ok(_commands.GetAllStates());
}