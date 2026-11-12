using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SmartX.Application.Services;

namespace SmartX.Api.Controllers;

// A resource filter runs before model binding, so even malformed benchmark
// requests return 404 outside Development.
[AttributeUsage(AttributeTargets.Class)]
public sealed class BenchmarkDevelopmentOnlyAttribute : Attribute, IResourceFilter
{
    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        var environment = context.HttpContext.RequestServices
            .GetRequiredService<IWebHostEnvironment>();
        if (!environment.IsDevelopment()) context.Result = new NotFoundResult();
    }

    public void OnResourceExecuted(ResourceExecutedContext context) { }
}

[ApiController]
[Route("api/benchmarks")]
[BenchmarkDevelopmentOnly]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class BenchmarkController : ControllerBase
{
    // One benchmark at a time per API process avoids overlapping measurements.
    private static readonly SemaphoreSlim Gate = new(1, 1);

    [HttpGet("history")]
    public IActionResult History(CancellationToken cancellationToken,
        [FromQuery] int maxSize = 100_000, [FromQuery] int repetitions = 11)
    {
        if (maxSize is < 1_000 or > 200_000 || repetitions is < 3 or > 31)
            return BadRequest(new
            {
                message = "maxSize must be 1000..200000; repetitions must be 3..31."
            });

        return Run(() => BenchmarkRunner.History(maxSize, repetitions, cancellationToken));
    }

    [HttpGet("prim")]
    public IActionResult Prim(CancellationToken cancellationToken,
        [FromQuery] int maxVertices = 2_000, [FromQuery] int repetitions = 11)
    {
        if (maxVertices is < 100 or > 5_000 || repetitions is < 3 or > 31)
            return BadRequest(new
            {
                message = "maxVertices must be 100..5000; repetitions must be 3..31."
            });

        return Run(() => BenchmarkRunner.Prim(maxVertices, repetitions, cancellationToken));
    }

    private IActionResult Run<T>(Func<T> benchmark)
    {
        if (!Gate.Wait(0))
            return Conflict(new { message = "A benchmark is already running. Try again shortly." });

        try
        {
            return Ok(benchmark());
        }
        finally
        {
            Gate.Release();
        }
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//