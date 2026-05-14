using IdentityService.Application.Abstractions;
using MediatR;
using SharedKernel.Application;

namespace IdentityService.Application.Commands.Logout;

public sealed class LogoutHandler(ITokenBlacklist blacklist) : IRequestHandler<LogoutCommand, Result>
{
    public async Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        await blacklist.RevokeAsync(request.Jti, request.TokenRemainingLifetime, cancellationToken);
        return Result.Success();
    }
}
