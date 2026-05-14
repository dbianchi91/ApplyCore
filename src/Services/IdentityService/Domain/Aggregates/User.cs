using IdentityService.Domain.Events;
using IdentityService.Domain.ValueObjects;
using SharedKernel.Domain;

namespace IdentityService.Domain.Aggregates;

public sealed class User : AggregateRoot<Guid>
{
    public Email Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public string Role { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }

    private User() { }

    public static User Register(Email email, string passwordHash, string role)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            PasswordHash = passwordHash,
            Role = role,
            CreatedAt = DateTimeOffset.UtcNow
        };
        user.RaiseDomainEvent(new UserRegistered(user.Id, email.Value));
        return user;
    }

    protected override void Apply(DomainEvent domainEvent) { }
}
