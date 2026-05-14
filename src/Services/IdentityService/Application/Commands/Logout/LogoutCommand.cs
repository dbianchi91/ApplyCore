using SharedKernel.Application;

namespace IdentityService.Application.Commands.Logout;

public sealed record LogoutCommand(string Jti, TimeSpan TokenRemainingLifetime) : ICommand;
