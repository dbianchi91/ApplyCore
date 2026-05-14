using ApplicationService.Application.Abstractions;
using ApplicationService.Application.Queries.GetApplication;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Infrastructure;
using ApplicationDomain = ApplicationService.Domain.Aggregates.Application;

namespace ApplicationService.Infrastructure.Persistence;

public sealed class ApplicationReadRepository(
    ApplicationReadDbContext readContext,
    IEventStore eventStore) : IApplicationRepository, IApplicationReadRepository
{
    private static string StreamId(Guid id) => $"application-{id}";

    public async Task<ApplicationDomain?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var events = await eventStore.ReadEventsAsync(StreamId(id), cancellationToken);
        if (!events.Any()) return null;
        return ApplicationDomain.Rehydrate(id, events);
    }

    public async Task<ApplicationDto?> FindDtoByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var model = await readContext.Applications
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

        if (model is null) return null;

        return new ApplicationDto(
            model.Id, model.StartupId, model.ProgramId,
            model.RequestedAmount, model.ApprovedAmount,
            model.Status, model.SubmittedAt, model.Version);
    }

    public async Task SaveAsync(ApplicationDomain application, CancellationToken cancellationToken = default)
    {
        var newEvents = application.DomainEvents.ToList();
        if (!newEvents.Any()) return;

        await eventStore.AppendEventsAsync(StreamId(application.Id),
            application.Version - newEvents.Count, newEvents, cancellationToken);

        var existing = await readContext.Applications.FindAsync([application.Id], cancellationToken);
        if (existing is null)
        {
            readContext.Applications.Add(new ApplicationReadModel
            {
                Id = application.Id,
                StartupId = application.StartupId,
                ProgramId = application.ProgramId,
                RequestedAmount = application.RequestedAmount,
                ApprovedAmount = application.ApprovedAmount,
                Status = application.Status.ToString(),
                SubmittedAt = application.SubmittedAt,
                Version = application.Version
            });
        }
        else
        {
            existing.Status = application.Status.ToString();
            existing.ApprovedAmount = application.ApprovedAmount;
            existing.Version = application.Version;
        }

        await readContext.SaveChangesAsync(cancellationToken);
        application.ClearDomainEvents();
    }
}
