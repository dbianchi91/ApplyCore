using SharedKernel.Application;

namespace ApplicationService.Application.Queries.GetApplication;

public sealed record GetApplicationQuery(Guid ApplicationId) : IQuery<ApplicationDto>;
