using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PerFi.API.Validation;
using PerFi.Application.Commands;
using PerFi.Application.Interfaces;
using PerFi.Domain.Entities.Insights;

namespace PerFi.API.Controllers;

[ApiController]
[Authorize]
[Route("api/update")]
public class UpdateController(IUpdateFormService updateFormService, IUpdateSaveService updateSaveService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Save([FromBody] SaveUpdateCommand command)
    {
        var result = await updateSaveService.SaveAsync(command, HttpContext.RequestAborted);
        if (result.IsFailure)
            return BadRequest(new { error = result.Error });

        // 200 means an earlier copy of this save already went through.
        return result.Value ? Ok() : StatusCode(StatusCodes.Status201Created);
    }

    [HttpGet("form")]
    public async Task<IActionResult> GetForm([FromQuery] DateOnly? date, [FromQuery] string? source)
    {
        var validationErrors = RequestValidator.ValidateDraftSource(source, out var draftSource);
        if (validationErrors.Count > 0)
            return BadRequest(validationErrors.ToValidationProblemDetails());

        return Ok(await updateFormService.GetFormAsync(date, draftSource, HttpContext.RequestAborted));
    }
}
