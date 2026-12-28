using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PerFi.API.Validation;
using PerFi.Application.Interfaces;

namespace PerFi.API.Controllers;

[ApiController]
[Authorize]
[Route("api/spending")]
public class SpendingController(ISpendingService spendingService) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary([FromQuery] string? month)
    {
        var validationErrors = RequestValidator.ValidateMonth(month, out var parsed);
        if (validationErrors.Count > 0)
            return BadRequest(validationErrors.ToValidationProblemDetails());

        return Ok(await spendingService.GetSummaryAsync(parsed, HttpContext.RequestAborted));
    }
}
