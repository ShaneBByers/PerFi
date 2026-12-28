using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PerFi.Application.Interfaces;
using PerFi.Domain.Entities;

namespace PerFi.API.Controllers;

[ApiController]
[Authorize]
[Route("api/retirement")]
public class RetirementController(IRetirementService retirementService, IRetirementPlanService planService) : ControllerBase
{
    [HttpGet("overview")]
    public async Task<IActionResult> GetOverview()
        => Ok(await retirementService.GetOverviewAsync(HttpContext.RequestAborted));

    [HttpGet("settings")]
    public async Task<IActionResult> GetSettings()
        => Ok(await planService.GetSettingsAsync(HttpContext.RequestAborted));

    [HttpPut("assumptions")]
    public async Task<IActionResult> SaveAssumptions([FromBody] RetirementAssumptions assumptions)
    {
        var result = await planService.SaveAssumptionsAsync(assumptions, HttpContext.RequestAborted);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : NoContent();
    }

    [HttpPut("allocation")]
    public async Task<IActionResult> SaveAllocation([FromBody] IReadOnlyList<AllocationStep> steps)
    {
        var result = await planService.SaveAllocationAsync(steps, HttpContext.RequestAborted);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : NoContent();
    }
}
