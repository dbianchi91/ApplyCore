using MassTransit;
using MediatR;
using SharedKernel.Application;
using StartupRegistryService.Application.Abstractions;
using StartupRegistryService.Contracts;
using StartupRegistryService.Domain.Aggregates;
using StartupRegistryService.Domain.ValueObjects;

namespace StartupRegistryService.Application.Commands.RegisterStartup;

public sealed class RegisterStartupHandler(
    IStartupRepository repository,
    IPublishEndpoint publisher) : IRequestHandler<RegisterStartupCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(RegisterStartupCommand request, CancellationToken cancellationToken)
    {
        var vatResult = VatNumber.Create(request.VatNumber);
        if (vatResult.IsFailure)
            return Result.Failure<Guid>(vatResult.Error);

        var exists = await repository.ExistsByVatNumberAsync(vatResult.Value.Value, cancellationToken);
        if (exists)
            return Result.Failure<Guid>("A startup with this VAT number already exists.");

        var startup = Startup.Register(request.LegalName, vatResult.Value, request.IncorporationDate);
        await repository.SaveAsync(startup, cancellationToken);

        await publisher.Publish(new StartupRegisteredIntegrationEvent(
            startup.Id, startup.LegalName, startup.VatNumber.Value, startup.CreatedAt),
            cancellationToken);

        return Result.Success(startup.Id);
    }
}
