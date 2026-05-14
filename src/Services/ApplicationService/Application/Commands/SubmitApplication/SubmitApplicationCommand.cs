using SharedKernel.Application;

namespace ApplicationService.Application.Commands.SubmitApplication;

public sealed record SubmitApplicationCommand(
    Guid StartupId, Guid ProgramId,
    decimal RequestedAmount, string Pitch) : ICommand<Guid>;
