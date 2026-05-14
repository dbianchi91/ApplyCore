using ApplicationService.Domain.Events;
using ApplicationService.Infrastructure.EventStore;
using FluentAssertions;
using MongoDB.Driver;
using SharedKernel.Domain;

namespace ApplicationService.Tests.Integration;

[Trait("Category", "Integration")]
[Collection("MongoDb")]
public class MongoEventStoreTests : IAsyncLifetime
{
    private readonly MongoContainerFixture _fixture;
    private MongoEventStore _sut = null!;

    public MongoEventStoreTests(MongoContainerFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        var client = new MongoClient(_fixture.ConnectionString);
        var db = client.GetDatabase($"test_{Guid.NewGuid():N}");
        _sut = new MongoEventStore(db, typeof(ApplicationSubmitted).Assembly);
        await _sut.EnsureIndexesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task AppendAndRead_SingleEvent_RoundTripsCorrectly()
    {
        var streamId = $"application-{Guid.NewGuid()}";
        var appId = Guid.NewGuid();
        DomainEvent[] events =
        [
            new ApplicationSubmitted(appId, Guid.NewGuid(), Guid.NewGuid(), 50_000m, "pitch", DateTimeOffset.UtcNow)
        ];

        await _sut.AppendEventsAsync(streamId, 0, events);
        var result = await _sut.ReadEventsAsync(streamId);

        result.Should().HaveCount(1);
        result[0].Should().BeOfType<ApplicationSubmitted>()
            .Which.ApplicationId.Should().Be(appId);
    }

    [Fact]
    public async Task AppendAndRead_MultipleEvents_PreservesOrder()
    {
        var streamId = $"application-{Guid.NewGuid()}";
        var appId = Guid.NewGuid();
        DomainEvent[] events =
        [
            new ApplicationSubmitted(appId, Guid.NewGuid(), Guid.NewGuid(), 50_000m, "pitch", DateTimeOffset.UtcNow),
            new ApplicationApproved(appId, 45_000m, DateTimeOffset.UtcNow)
        ];

        await _sut.AppendEventsAsync(streamId, 0, events);
        var result = await _sut.ReadEventsAsync(streamId);

        result.Should().HaveCount(2);
        result[0].Should().BeOfType<ApplicationSubmitted>();
        result[1].Should().BeOfType<ApplicationApproved>();
    }

    [Fact]
    public async Task AppendEvents_OptimisticConcurrencyConflict_ThrowsInvalidOperationException()
    {
        var streamId = $"application-{Guid.NewGuid()}";
        var appId = Guid.NewGuid();
        DomainEvent[] events =
        [
            new ApplicationSubmitted(appId, Guid.NewGuid(), Guid.NewGuid(), 50_000m, "pitch", DateTimeOffset.UtcNow)
        ];

        await _sut.AppendEventsAsync(streamId, 0, events);

        var act = async () => await _sut.AppendEventsAsync(streamId, 0, events);
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*concurrency*");
    }

    [Fact]
    public async Task ReadEvents_UnknownStream_ReturnsEmptyList()
    {
        var result = await _sut.ReadEventsAsync("application-nonexistent");
        result.Should().BeEmpty();
    }
}
