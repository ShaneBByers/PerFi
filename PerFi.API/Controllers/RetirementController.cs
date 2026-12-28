using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PerFi.API.Requests;
using PerFi.API.Validation;
using PerFi.Application.Interfaces;
using PerFi.Application.Services.Retirement;
using PerFi.Domain.Entities;
using PerFi.Domain.Results;

namespace PerFi.API.Controllers;

[ApiController]
[Authorize]
[Route("api/retirement")]
public class RetirementController(IRetirementService retirementService, IRetirementPlanService planService) : ControllerBase
{
    [HttpGet("overview")]
    public async Task<IActionResult> GetOverview()
        => Ok(await retirementService.GetOverviewAsync(cancellationToken: HttpContext.RequestAborted));

    [HttpPost("whatif")]
    public async Task<IActionResult> WhatIf([FromBody] WhatIf request)
    {
        var errors = RequestValidator.ValidateWhatIf(request);
        if (errors.Count > 0)
            return BadRequest(errors.ToValidationProblemDetails());

        return Ok(await retirementService.GetOverviewAsync(request, HttpContext.RequestAborted));
    }

    [HttpGet("scenarios")]
    public async Task<IActionResult> GetScenarios()
        => Ok(await planService.GetScenariosAsync(HttpContext.RequestAborted));

    [HttpPost("scenarios")]
    public async Task<IActionResult> AddScenario([FromBody] RetirementScenario scenario)
    {
        var result = await planService.SaveScenarioAsync(scenario with { Id = 0 }, HttpContext.RequestAborted);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : StatusCode(StatusCodes.Status201Created);
    }

    [HttpPut("scenarios/{id}")]
    public async Task<IActionResult> UpdateScenario([FromRoute] int id, [FromBody] RetirementScenario scenario)
    {
        var result = await planService.SaveScenarioAsync(scenario with { Id = id }, HttpContext.RequestAborted);
        return ToResult(result);
    }

    [HttpDelete("scenarios/{id}")]
    public async Task<IActionResult> DeleteScenario([FromRoute] int id)
        => ToResult(await planService.DeleteScenarioAsync(id, HttpContext.RequestAborted));

    [HttpGet("smallest")]
    public async Task<IActionResult> GetSmallestAmount([FromQuery] int? fromAge)
        => Ok(await retirementService.GetSmallestAmountAsync(fromAge, HttpContext.RequestAborted));

    [HttpGet("settings")]
    public async Task<IActionResult> GetSettings()
        => Ok(await planService.GetSettingsAsync(HttpContext.RequestAborted));

    [HttpPut("assumptions")]
    public async Task<IActionResult> SaveAssumptions([FromBody] RetirementAssumptions assumptions)
        => ToResult(await planService.SaveAssumptionsAsync(assumptions, HttpContext.RequestAborted));

    [HttpGet("ages")]
    public async Task<IActionResult> GetRetireAges()
        => Ok(await retirementService.GetRetireAgesAsync(HttpContext.RequestAborted));

    [HttpPost("withdrawals")]
    public async Task<IActionResult> GetWithdrawals([FromBody] WithdrawalChoices request)
    {
        var result = await retirementService.GetWithdrawalsAsync(request, HttpContext.RequestAborted);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : Ok(result.Value);
    }

    [HttpPost("simulate")]
    public async Task<IActionResult> Simulate([FromBody] SimulationRequest request)
    {
        var result = await retirementService.SimulateAsync(request, HttpContext.RequestAborted);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : Ok(result.Value);
    }

    [HttpGet("allocation")]
    public async Task<IActionResult> GetAllocation()
        => Ok(await retirementService.GetAllocationStatusAsync(HttpContext.RequestAborted));

    [HttpPut("allocation")]
    public async Task<IActionResult> SaveAllocation([FromBody] IReadOnlyList<AllocationStep> steps)
        => ToResult(await planService.SaveAllocationAsync(steps, HttpContext.RequestAborted));

    [HttpGet("budget")]
    public async Task<IActionResult> GetBudget()
        => Ok(await retirementService.GetBudgetAsync(HttpContext.RequestAborted));

    [HttpPut("budget/categories/{categoryId}")]
    public async Task<IActionResult> SaveCategoryBudget([FromRoute] int categoryId, [FromBody] SaveBudgetRequest request)
        => ToResult(await retirementService.SaveCategoryBudgetAsync(
            new CategoryBudget(categoryId, request.YearlyAmount, request.StartAge, request.EndAge), HttpContext.RequestAborted));

    [HttpDelete("budget/categories/{categoryId}")]
    public async Task<IActionResult> ResetCategoryBudget([FromRoute] int categoryId)
        => ToResult(await retirementService.ResetCategoryBudgetAsync(categoryId, HttpContext.RequestAborted));

    [HttpPost("budget/extras")]
    public async Task<IActionResult> AddExtra([FromBody] SaveExtraExpenseRequest request)
    {
        var result = await retirementService.AddExtraExpenseAsync(ToExpense(0, request), HttpContext.RequestAborted);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : StatusCode(StatusCodes.Status201Created);
    }

    [HttpPut("budget/extras/{id}")]
    public async Task<IActionResult> UpdateExtra([FromRoute] int id, [FromBody] SaveExtraExpenseRequest request)
        => ToResult(await retirementService.UpdateExtraExpenseAsync(ToExpense(id, request), HttpContext.RequestAborted));

    [HttpDelete("budget/extras/{id}")]
    public async Task<IActionResult> DeleteExtra([FromRoute] int id)
        => ToResult(await retirementService.DeleteExtraExpenseAsync(id, HttpContext.RequestAborted));

    private static ExtraExpense ToExpense(int id, SaveExtraExpenseRequest request)
        => new(id, request.Name ?? string.Empty, request.YearlyAmount, request.StartAge, request.EndAge);

    private IActionResult ToResult(Result result)
    {
        if (!result.IsFailure)
            return NoContent();

        return result.Error?.Contains("not found", StringComparison.OrdinalIgnoreCase) == true
            ? NotFound(new { error = result.Error })
            : BadRequest(new { error = result.Error });
    }
}
