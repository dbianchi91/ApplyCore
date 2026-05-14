using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using IdentityService.Application.Commands.Login;
using IdentityService.Application.Commands.Logout;
using IdentityService.Application.Commands.Register;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController(ISender sender) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register(RegisterUserCommand command, CancellationToken ct)
    {
        var result = await sender.Send(command, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Register), new { id = result.Value }, result.Value)
            : BadRequest(result.Error);
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginCommand command, CancellationToken ct)
    {
        var result = await sender.Send(command, ct);
        return result.IsSuccess
            ? Ok(new { token = result.Value })
            : Unauthorized(result.Error);
    }

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        var jti = User.FindFirstValue(JwtRegisteredClaimNames.Jti);
        var exp = User.FindFirstValue(JwtRegisteredClaimNames.Exp);

        if (jti is null || exp is null)
            return BadRequest("Invalid token claims.");

        var expiry = DateTimeOffset.FromUnixTimeSeconds(long.Parse(exp));
        var remaining = expiry - DateTimeOffset.UtcNow;

        if (remaining > TimeSpan.Zero)
            await sender.Send(new LogoutCommand(jti, remaining), ct);

        return NoContent();
    }
}
