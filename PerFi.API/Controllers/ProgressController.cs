using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PerFi.API.Validation;
using PerFi.Application.Interfaces;

namespace PerFi.API.Controllers;

[ApiController]
[Authorize]
[Route("api/progress")]
public class ProgressController(IProgressService progressService) : ControllerBase
{
    [HttpGet("milestones")]
    public async Task<IActionResult> GetMilestones([FromQuery] string? series)
    {
        var validationErrors = RequestValidator.ValidateSeries(series, out var parsed);
        if (validationErrors.Count > 0)
            return BadRequest(validationErrors.ToValidationProblemDetails());

        return Ok(await progressService.GetMilestonesAsync(parsed, HttpContext.RequestAborted));
    }

    [HttpGet("upcoming")]
    public async Task<IActionResult> GetUpcoming()
        => Ok(await progressService.GetUpcomingAsync(HttpContext.RequestAborted));

    [HttpGet("years")]
    public async Task<IActionResult> GetYears()
        => Ok(await progressService.GetYearsAsync(HttpContext.RequestAborted));

    [HttpGet("debt")]
    public async Task<IActionResult> GetDebt()
        => Ok(await progressService.GetDebtAsync(HttpContext.RequestAborted));
}
