using MediatR;
using SharedKernel.Application;
using StartupRegistryService.Application.Abstractions;

namespace StartupRegistryService.Application.Queries.GetStartup;

public sealed class GetStartupHandler(
    IStartupRepository repository,
    IStartupCache cache) : IRequestHandler<GetStartupQuery, Result<StartupDto>>
{
    public async Task<Result<StartupDto>> Handle(GetStartupQuery request, CancellationToken cancellationToken)
    {
        var cached = await cache.GetAsync(request.StartupId, cancellationToken);
        if (cached is not null)
            return Result.Success(cached);

        var startup = await repository.FindByIdAsync(request.StartupId, cancellationToken);
        if (startup is null)
            return Result.Failure<StartupDto>($"Startup {request.StartupId} not found.");

        var dto = new StartupDto(startup.Id, startup.LegalName, startup.VatNumber.Value,
            startup.IncorporationDate, startup.Status.ToString(), startup.CreatedAt);

        await cache.SetAsync(dto, cancellationToken);
        return Result.Success(dto);
    }
}
