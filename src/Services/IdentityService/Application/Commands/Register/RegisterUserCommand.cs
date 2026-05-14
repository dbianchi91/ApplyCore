using SharedKernel.Application;

namespace IdentityService.Application.Commands.Register;

public sealed record RegisterUserCommand(
    string Email,
    string Password,
    string Role = "Startup") : ICommand<Guid>;
