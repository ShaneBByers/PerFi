using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PerFi.Application.Commands;
using PerFi.Application.Interfaces;
using PerFi.Domain.Results;

namespace PerFi.API.Controllers;

[ApiController]
[Authorize]
[Route("api/paychecks")]
public class PaychecksController(IPaycheckService paycheckService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
        => Ok(await paycheckService.GetPaychecksAsync(HttpContext.RequestAborted));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SavePaycheckCommand command)
    {
        var result = await paycheckService.CreateAsync(command, HttpContext.RequestAborted);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : StatusCode(StatusCodes.Status201Created);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update([FromRoute] int id, [FromBody] SavePaycheckCommand command)
        => ToResult(await paycheckService.UpdateAsync(id, command, HttpContext.RequestAborted));

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete([FromRoute] int id)
        => ToResult(await paycheckService.DeleteAsync(id, HttpContext.RequestAborted));

    private IActionResult ToResult(Result result)
    {
        if (!result.IsFailure)
            return NoContent();

        return result.Error?.Contains("not found", StringComparison.OrdinalIgnoreCase) == true
            ? NotFound(new { error = result.Error })
            : BadRequest(new { error = result.Error });
    }
}
