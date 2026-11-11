using Microsoft.AspNetCore.Mvc;
using SmartX.Application.Interfaces;

namespace SmartX.Api.Controllers;

// Thin on purpose: validation and clamping here, the tree work lives in HistoryStore.
[ApiController]
[Route("api/history")]
public class HistoryController : ControllerBase
{
    private const int DefaultLimit = 1000;
    private const int MaxLimit = 10_000;

    private readonly IHistoryStore _history;

    public HistoryController(IHistoryStore history)
    {
        _history = history;
    }

    // Range is inclusive at both ends. Leave from/to out to cover the whole history.
    // Offsets are accepted ("...T14:00:00+02:00") and converted to UTC; responses are UTC.
    [HttpGet("{deviceMac}")]
    public IActionResult Query(
        string deviceMac,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int limit = DefaultLimit,
        [FromQuery] bool newestFirst = false)
    {
        DateTime fromUtc = from?.UtcDateTime ?? DateTime.MinValue;
        DateTime toUtc = to?.UtcDateTime ?? DateTime.MaxValue;

        if (fromUtc > toUtc)
            return BadRequest(new { message = "'from' must not be later than 'to'." });

        limit = Math.Clamp(limit, 1, MaxLimit);

        var result = _history.QueryRange(deviceMac, fromUtc, toUtc, limit, newestFirst);
        return result is null
            ? NotFound(new { message = $"No history for device '{deviceMac}'." })
            : Ok(result);
    }

    [HttpGet("stats")]
    public IActionResult Stats() => Ok(_history.GetStats());
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//