using Testcontainers.PostgreSql;

namespace ApplicationService.Tests.Integration;

[CollectionDefinition("PostgresAndMongo")]
public class PostgresAndMongoCollection
    : ICollectionFixture<PostgresContainerFixture>,
      ICollectionFixture<MongoContainerFixture> { }

public sealed class PostgresContainerFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public Task InitializeAsync() => _container.StartAsync();
    public Task DisposeAsync() => _container.DisposeAsync().AsTask();
}
