using EvaluationService.Application.Commands.SubmitEvaluation;
using EvaluationService.Application.Queries.GetEvaluation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EvaluationService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class EvaluationsController(ISender sender) : ControllerBase
{
    [HttpPost("{id:guid}/complete")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Complete(Guid id, SubmitEvaluationRequest request, CancellationToken ct)
    {
        var command = new SubmitEvaluationCommand(id, request.Outcome, request.Score, request.ApprovedAmount, request.Reason);
        var result = await sender.Send(command, ct);
        return result.IsSuccess ? NoContent() : result.Error.Contains("not found") ? NotFound(result.Error) : BadRequest(result.Error);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(EvaluationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new GetEvaluationQuery(id), ct);
        return result.IsSuccess ? Ok(result.Value) : NotFound(result.Error);
    }
}

public sealed record SubmitEvaluationRequest(
    string Outcome, decimal Score, decimal? ApprovedAmount, string? Reason);
