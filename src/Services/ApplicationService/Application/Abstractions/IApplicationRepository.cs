using ApplicationDomain = ApplicationService.Domain.Aggregates.Application;

namespace ApplicationService.Application.Abstractions;

public interface IApplicationRepository
{
    Task<ApplicationDomain?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task SaveAsync(ApplicationDomain application, CancellationToken cancellationToken = default);
}
