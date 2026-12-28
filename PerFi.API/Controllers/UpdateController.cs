using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PerFi.API.Validation;
using PerFi.Application.Interfaces;
using PerFi.Domain.Entities.Insights;

namespace PerFi.API.Controllers;

[ApiController]
[Authorize]
[Route("api/update")]
public class UpdateController(IUpdateFormService updateFormService) : ControllerBase
{
    [HttpGet("form")]
    public async Task<IActionResult> GetForm([FromQuery] DateOnly? date, [FromQuery] string? source)
    {
        var validationErrors = RequestValidator.ValidateDraftSource(source, out var draftSource);
        if (validationErrors.Count > 0)
            return BadRequest(validationErrors.ToValidationProblemDetails());

        return Ok(await updateFormService.GetFormAsync(date, draftSource, HttpContext.RequestAborted));
    }
}
