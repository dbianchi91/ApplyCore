using ApplicationService.Application.Abstractions;
using MediatR;
using SharedKernel.Application;

namespace ApplicationService.Application.Queries.GetApplication;

public sealed class GetApplicationHandler(IApplicationReadRepository readRepository)
    : IRequestHandler<GetApplicationQuery, Result<ApplicationDto>>
{
    public async Task<Result<ApplicationDto>> Handle(GetApplicationQuery request, CancellationToken cancellationToken)
    {
        var dto = await readRepository.FindDtoByIdAsync(request.ApplicationId, cancellationToken);

        if (dto is null)
            return Result.Failure<ApplicationDto>($"Application {request.ApplicationId} not found.");

        return Result.Success(dto);
    }
}
