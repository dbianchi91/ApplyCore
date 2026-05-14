using IdentityService.Application.Abstractions;
using IdentityService.Domain.Aggregates;
using IdentityService.Domain.ValueObjects;
using MediatR;
using SharedKernel.Application;

namespace IdentityService.Application.Commands.Register;

public sealed class RegisterUserHandler(
    IUserRepository repository,
    IPasswordHasher passwordHasher) : IRequestHandler<RegisterUserCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        var emailResult = Email.Create(request.Email);
        if (emailResult.IsFailure)
            return Result.Failure<Guid>(emailResult.Error);

        var existing = await repository.FindByEmailAsync(emailResult.Value.Value, cancellationToken);
        if (existing is not null)
            return Result.Failure<Guid>("A user with this email already exists.");

        var hash = passwordHasher.Hash(request.Password);
        var user = User.Register(emailResult.Value, hash, request.Role);

        await repository.SaveAsync(user, cancellationToken);
        return Result.Success(user.Id);
    }
}
