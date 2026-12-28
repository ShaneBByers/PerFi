using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PerFi.API.Requests;
using PerFi.API.Validation;
using PerFi.Application.Commands;
using PerFi.Application.Interfaces;

namespace PerFi.API.Controllers;

[ApiController]
[Authorize]
[Route("api/goals")]
public class GoalsController(IGoalService goalService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
        => Ok(await goalService.GetProgressAsync(HttpContext.RequestAborted));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SaveGoalRequest request)
    {
        var errors = RequestValidator.ValidateGoal(request);
        if (errors.Count > 0)
            return BadRequest(errors.ToValidationProblemDetails());

        var result = await goalService.CreateAsync(ToCommand(request), HttpContext.RequestAborted);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : StatusCode(StatusCodes.Status201Created);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update([FromRoute] int id, [FromBody] SaveGoalRequest request)
    {
        var errors = RequestValidator.ValidateGoal(request);
        if (errors.Count > 0)
            return BadRequest(errors.ToValidationProblemDetails());

        var result = await goalService.UpdateAsync(id, ToCommand(request), HttpContext.RequestAborted);
        return result.IsFailure ? NotFound(new { error = result.Error }) : NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        var result = await goalService.DeleteAsync(id, HttpContext.RequestAborted);
        return result.IsFailure ? NotFound(new { error = result.Error }) : NoContent();
    }

    private static SaveGoalCommand ToCommand(SaveGoalRequest request)
        => new(request.Name, request.Measure, request.TargetAmount, request.TargetDate, request.AccountId);
}
