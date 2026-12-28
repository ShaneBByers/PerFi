using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PerFi.API.Requests;
using PerFi.API.Validation;
using PerFi.Application.Commands;
using PerFi.Application.Interfaces;

namespace PerFi.API.Controllers;

[ApiController]
[Authorize]
[Route("api/savings")]
public class SavingsController(ISavingsService savingsService) : ControllerBase
{
    [HttpGet("contributions")]
    public async Task<IActionResult> GetContributions([FromQuery] int? year)
    {
        var validationErrors = RequestValidator.ValidateYear(year);
        if (validationErrors.Count > 0)
            return BadRequest(validationErrors.ToValidationProblemDetails());

        return Ok(await savingsService.GetContributionsAsync(year, HttpContext.RequestAborted));
    }

    [HttpGet("paycheck")]
    public async Task<IActionResult> GetPaycheck([FromQuery] int? year)
    {
        var validationErrors = RequestValidator.ValidateYear(year);
        if (validationErrors.Count > 0)
            return BadRequest(validationErrors.ToValidationProblemDetails());

        return Ok(await savingsService.GetPaycheckAsync(year, HttpContext.RequestAborted));
    }

    [HttpGet("plan")]
    public async Task<IActionResult> GetPlan()
        => Ok(await savingsService.GetPlanAsync(HttpContext.RequestAborted));

    [HttpPost("plan/preview")]
    public async Task<IActionResult> PreviewPlan([FromBody] PlanPreviewRequest request)
    {
        var validationErrors = RequestValidator.ValidateCreateAccountContributionPlanRequest(request.Plan);
        if (validationErrors.Count > 0)
            return BadRequest(validationErrors.ToValidationProblemDetails());

        var plan = request.Plan;
        var result = await savingsService.PreviewPlanAsync(
            new CreateAccountContributionPlanCommand(
                request.AccountId,
                plan.ContributorType,
                plan.EffectiveDate,
                plan.DollarAmountPerPayCycle,
                plan.DollarAmountPerPayCycleAnnualIncrease,
                plan.DollarAmountAnnual,
                plan.DollarAmountAnnualIncrease,
                plan.PercentagePerPayCycle,
                plan.PercentagePerPayCycleAnnualIncrease,
                plan.PercentageAnnual,
                plan.PercentageAnnualIncrease),
            HttpContext.RequestAborted);

        if (result.IsFailure)
            return BadRequest(new { error = result.Error });

        return Ok(result.Value);
    }
}
