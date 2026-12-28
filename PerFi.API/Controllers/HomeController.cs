using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PerFi.API.Validation;
using PerFi.Application.Interfaces;

namespace PerFi.API.Controllers;

[ApiController]
[Authorize]
[Route("api/home")]
public class HomeController(IHomeService homeService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] string? range)
    {
        var validationErrors = RequestValidator.ValidateRange(range, out var parsed);
        if (validationErrors.Count > 0)
            return BadRequest(validationErrors.ToValidationProblemDetails());

        return Ok(await homeService.GetOverviewAsync(parsed, HttpContext.RequestAborted));
    }
}
