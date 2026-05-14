using IdentityService.Application.Abstractions;
using IdentityService.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Infrastructure.Persistence;

public sealed class UserRepository(IdentityDbContext context) : IUserRepository
{
    public async Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        await context.Users.FirstOrDefaultAsync(u => u.Email.Value == email, cancellationToken);

    public async Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await context.Users.FindAsync([id], cancellationToken);

    public async Task SaveAsync(User user, CancellationToken cancellationToken = default)
    {
        var entry = context.Entry(user);
        if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            context.Users.Add(user);
        await context.SaveChangesAsync(cancellationToken);
        user.ClearDomainEvents();
    }
}
