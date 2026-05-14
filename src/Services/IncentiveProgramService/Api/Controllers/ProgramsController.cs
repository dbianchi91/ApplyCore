using IncentiveProgramService.Application.Commands.CreateProgram;
using IncentiveProgramService.Application.Queries.GetPrograms;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IncentiveProgramService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class ProgramsController(ISender sender) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateProgramCommand command, CancellationToken ct)
    {
        var result = await sender.Send(command, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetAll), new { }, result.Value)
            : BadRequest(result.Error);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ProgramDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var result = await sender.Send(new GetProgramsQuery(), ct);
        return result.IsSuccess ? Ok(result.Value) : StatusCode(500, result.Error);
    }
}
