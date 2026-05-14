using IdentityService.Application.Abstractions;
using MediatR;
using SharedKernel.Application;

namespace IdentityService.Application.Commands.Login;

public sealed class LoginHandler(
    IUserRepository repository,
    IPasswordHasher passwordHasher,
    IJwtTokenGenerator tokenGenerator) : IRequestHandler<LoginCommand, Result<string>>
{
    public async Task<Result<string>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await repository.FindByEmailAsync(request.Email.ToLowerInvariant(), cancellationToken);
        if (user is null || !passwordHasher.Verify(request.Password, user.PasswordHash))
            return Result.Failure<string>("Invalid credentials.");

        var token = tokenGenerator.Generate(user);
        return Result.Success(token);
    }
}
