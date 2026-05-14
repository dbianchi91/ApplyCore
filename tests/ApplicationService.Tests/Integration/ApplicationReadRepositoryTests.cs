using ApplicationService.Domain.Events;
using ApplicationService.Infrastructure.EventStore;
using ApplicationService.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using ApplicationDomain = ApplicationService.Domain.Aggregates.Application;

namespace ApplicationService.Tests.Integration;

[Trait("Category", "Integration")]
[Collection("PostgresAndMongo")]
public class ApplicationReadRepositoryTests : IAsyncLifetime
{
    private readonly PostgresContainerFixture _postgres;
    private readonly MongoContainerFixture _mongo;
    private ApplicationReadRepository _sut = null!;
    private ApplicationReadDbContext _dbContext = null!;

    public ApplicationReadRepositoryTests(
        PostgresContainerFixture postgres,
        MongoContainerFixture mongo)
    {
        _postgres = postgres;
        _mongo = mongo;
    }

    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<ApplicationReadDbContext>()
            .UseNpgsql(_postgres.ConnectionString)
            .Options;

        _dbContext = new ApplicationReadDbContext(options);
        await _dbContext.Database.MigrateAsync();

        var mongoClient = new MongoClient(_mongo.ConnectionString);
        var mongoDb = mongoClient.GetDatabase($"test_{Guid.NewGuid():N}");
        var eventStore = new MongoEventStore(mongoDb, typeof(ApplicationSubmitted).Assembly);
        await eventStore.EnsureIndexesAsync();

        _sut = new ApplicationReadRepository(_dbContext, eventStore);
    }

    public async Task DisposeAsync()
    {
        await _dbContext.DisposeAsync();
    }

    [Fact]
    public async Task SaveAsync_NewApplication_CanBeFoundById()
    {
        var app = ApplicationDomain.Submit(Guid.NewGuid(), Guid.NewGuid(), 75_000m, "We innovate.");

        await _sut.SaveAsync(app);
        var found = await _sut.FindByIdAsync(app.Id);

        found.Should().NotBeNull();
        found!.RequestedAmount.Should().Be(75_000m);
        found.Status.ToString().Should().Be("Submitted");
    }

    [Fact]
    public async Task FindByIdAsync_NonExistentId_ReturnsNull()
    {
        var result = await _sut.FindByIdAsync(Guid.NewGuid());
        result.Should().BeNull();
    }
}
