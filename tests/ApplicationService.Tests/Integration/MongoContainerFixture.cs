using Testcontainers.MongoDb;

namespace ApplicationService.Tests.Integration;

[CollectionDefinition("MongoDb")]
public class MongoDbCollection : ICollectionFixture<MongoContainerFixture> { }

public sealed class MongoContainerFixture : IAsyncLifetime
{
    private readonly MongoDbContainer _container = new MongoDbBuilder()
        .WithImage("mongo:7")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public Task InitializeAsync() => _container.StartAsync();
    public Task DisposeAsync() => _container.DisposeAsync().AsTask();
}
