using SharedKernel.Application;

namespace IdentityService.Application.Commands.Login;

public sealed record LoginCommand(string Email, string Password) : ICommand<string>;
