using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PerFi.API.Validation;
using PerFi.Application.Interfaces;
using PerFi.Domain.Entities.Insights;

namespace PerFi.API.Controllers;

[ApiController]
[Authorize]
[Route("api/networth")]
public class NetWorthController(INetWorthService netWorthService) : ControllerBase
{
    [HttpGet("summary")]
    public Task<IActionResult> GetSummary([FromQuery] string? range)
        => ForRange(range, parsed => netWorthService.GetSummaryAsync(parsed, HttpContext.RequestAborted));

    [HttpGet("investments")]
    public Task<IActionResult> GetInvestments([FromQuery] string? range)
        => ForRange(range, parsed => netWorthService.GetInvestmentsAsync(parsed, HttpContext.RequestAborted));

    [HttpGet("history")]
    public Task<IActionResult> GetHistory([FromQuery] string? range)
        => ForRange(range, parsed => netWorthService.GetHistoryAsync(parsed, HttpContext.RequestAborted));

    private async Task<IActionResult> ForRange<T>(string? range, Func<EntryRange, Task<T>> get)
    {
        var validationErrors = RequestValidator.ValidateRange(range, out var parsed);
        if (validationErrors.Count > 0)
            return BadRequest(validationErrors.ToValidationProblemDetails());

        return Ok(await get(parsed));
    }
}
