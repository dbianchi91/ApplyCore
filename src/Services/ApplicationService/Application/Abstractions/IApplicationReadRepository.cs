using ApplicationService.Application.Queries.GetApplication;

namespace ApplicationService.Application.Abstractions;

public interface IApplicationReadRepository
{
    Task<ApplicationDto?> FindDtoByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
