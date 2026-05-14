using FluentAssertions;
using IdentityService.Domain.Aggregates;
using IdentityService.Domain.ValueObjects;
using IdentityService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Tests.Integration;

[Trait("Category", "Integration")]
[Collection("Postgres")]
public class UserRepositoryTests : IAsyncLifetime
{
    private readonly PostgresContainerFixture _fixture;
    private IdentityDbContext _dbContext = null!;
    private UserRepository _sut = null!;

    public UserRepositoryTests(PostgresContainerFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseNpgsql(_fixture.ConnectionString)
            .Options;
        _dbContext = new IdentityDbContext(options);
        await _dbContext.Database.MigrateAsync();
        _sut = new UserRepository(_dbContext);
    }

    public async Task DisposeAsync() => await _dbContext.DisposeAsync();

    [Fact]
    public async Task SaveAsync_NewUser_CanBeFoundByEmail()
    {
        var email = Email.Create($"test-{Guid.NewGuid()}@example.com").Value;
        var user = User.Register(email, "hashed_pw", "Startup");

        await _sut.SaveAsync(user);
        var found = await _sut.FindByEmailAsync(email.Value);

        found.Should().NotBeNull();
        found!.Id.Should().Be(user.Id);
    }

    [Fact]
    public async Task FindByEmailAsync_NonExistentEmail_ReturnsNull()
    {
        var result = await _sut.FindByEmailAsync("nobody@example.com");
        result.Should().BeNull();
    }

    [Fact]
    public async Task SaveAsync_DuplicateEmail_ThrowsDbUpdateException()
    {
        var email = Email.Create($"dup-{Guid.NewGuid()}@example.com").Value;
        var user1 = User.Register(email, "hash1", "Startup");
        var user2 = User.Register(email, "hash2", "Startup");

        await _sut.SaveAsync(user1);
        var act = async () => await _sut.SaveAsync(user2);

        await act.Should().ThrowAsync<Exception>();
    }
}
