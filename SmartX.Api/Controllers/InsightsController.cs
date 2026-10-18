using Microsoft.AspNetCore.Mvc;
using SmartX.Application.DTOs;
using SmartX.Application.Interfaces;

namespace SmartX.Api.Controllers;

[ApiController]
[Route("api/insights")]
public class InsightsController : ControllerBase
{
    private readonly IPredictionEngine _prediction;
    private readonly IDeviceSearchService _search;

    public InsightsController(IPredictionEngine prediction, IDeviceSearchService search)
    {
        _prediction = prediction;
        _search = search;
    }

    [HttpGet("suggestions")]
    public ActionResult<IReadOnlyList<SuggestionDto>> Suggestions([FromQuery] int max = 5) =>
        Ok(_prediction.GetSuggestions(Math.Clamp(max, 1, 10)));

    // POST because a search is a recorded event (it changes learned history), not a pure read.
    [HttpPost("search")]
    public ActionResult<IReadOnlyList<DeviceSummaryDto>> Search([FromBody] DeviceSearchRequestDto request) =>
        Ok(_search.Search(request));
}