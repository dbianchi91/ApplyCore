# ApplyCore Hardening Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Resolve all critical and medium issues from the best-practices analysis: Docker secrets, event type registry refactor, saga fault consumer, Polly resilience in SharedKernel, MassTransit retry, unit + integration test coverage, and Azure DevOps CI/CD pipeline.

**Architecture:** SharedKernel-first — HTTP and DB resilience policies are centralised in `SharedKernel/Resilience/`. Each service adds one line to adopt them. Integration tests use Testcontainers with real containers (no mocks for infrastructure). Azure DevOps pipeline runs unit and integration jobs in parallel, then a security scan.

**Tech Stack:** .NET 9, xUnit, NSubstitute, FluentAssertions, MassTransit 8.4, MassTransit.Testing, Testcontainers (.PostgreSql, .MongoDb), Microsoft.Extensions.Http.Resilience 9.0, Microsoft.Extensions.Resilience 9.0, Docker Compose secrets, Azure DevOps YAML

---

## File Map

### New files
| Path | Responsibility |
|------|---------------|
| `secrets/mongo_password.txt` | Dev secret value for MongoDB |
| `secrets/redis_password.txt` | Dev secret value for Redis |
| `secrets/rabbitmq_password.txt` | Dev secret value for RabbitMQ |
| `src/SharedKernel/Resilience/ResilienceExtensions.cs` | Polly HTTP + DB pipeline extension methods |
| `src/Services/ApplicationService/Application/Consumers/EvaluationCompletedFaultConsumer.cs` | Compensation when EvaluationCompleted exhausts all retries |
| `tests/ApplicationService.Tests/Integration/MongoContainerFixture.cs` | Testcontainers MongoDB fixture |
| `tests/ApplicationService.Tests/Integration/PostgresContainerFixture.cs` | Testcontainers PostgreSQL fixture |
| `tests/ApplicationService.Tests/Integration/MongoEventStoreTests.cs` | Integration tests for MongoEventStore |
| `tests/ApplicationService.Tests/Integration/ApplicationReadRepositoryTests.cs` | Integration tests for ApplicationReadRepository |
| `tests/IdentityService.Tests/Integration/PostgresContainerFixture.cs` | Testcontainers PostgreSQL fixture |
| `tests/IdentityService.Tests/Integration/UserRepositoryTests.cs` | Integration tests for UserRepository |
| `tests/EvaluationService.Tests/Application/SubmitEvaluationHandlerTests.cs` | Unit tests for SubmitEvaluationHandler |
| `tests/ApplicationService.Tests/Application/EvaluationCompletedConsumerTests.cs` | Unit tests for EvaluationCompletedConsumer |
| `tests/ApplicationService.Tests/Application/DisbursementResultConsumerTests.cs` | Unit tests for DisbursementResultConsumer |
| `tests/NotificationService.Tests/Application/EvaluationCompletedNotificationConsumerTests.cs` | Unit tests for EvaluationCompletedNotificationConsumer |
| `azure-pipelines.yml` | Azure DevOps CI/CD pipeline |

### Modified files
| Path | Change |
|------|--------|
| `docker-compose.yml` | Add secrets for mongo/redis/rabbitmq containers; fix 6 postgres service passwords |
| `.env.example` | Remove POSTGRES_PASSWORD, add secrets/ note |
| `src/SharedKernel/SharedKernel.csproj` | Add resilience NuGet packages |
| `src/Services/ApplicationService/Infrastructure/EventStore/MongoEventStore.cs` | Assembly scanning instead of manual dict |
| `src/Services/ApplicationService/Api/Program.cs` | Factory DI for MongoEventStore, add fault consumer, add MassTransit retry |
| `src/Services/StartupRegistryService/Api/Program.cs` | Add MassTransit retry |
| `src/Services/IncentiveProgramService/Api/Program.cs` | Add MassTransit retry |
| `src/Services/EvaluationService/Api/Program.cs` | Add MassTransit retry |
| `src/Services/DisbursementService/Api/Program.cs` | Add MassTransit retry |
| `src/Services/NotificationService/Api/Program.cs` | Add MassTransit retry |
| `tests/ApplicationService.Tests/ApplicationService.Tests.csproj` | Add MassTransit.Testing, Testcontainers, coverlet |
| `tests/IdentityService.Tests/IdentityService.Tests.csproj` | Add Testcontainers, coverlet |
| `tests/EvaluationService.Tests/EvaluationService.Tests.csproj` | Add NSubstitute reference to Application layer |
| `tests/NotificationService.Tests/NotificationService.Tests.csproj` | Add MassTransit.Testing |

---

## Task 1 — Docker secret files

**Files:**
- Create: `secrets/mongo_password.txt`
- Create: `secrets/redis_password.txt`
- Create: `secrets/rabbitmq_password.txt`

- [ ] **Step 1: Create the three secret files**

```
secrets/mongo_password.txt  → content: dev_mongo_pw
secrets/redis_password.txt  → content: dev_redis_pw
secrets/rabbitmq_password.txt → content: dev_rabbit_pw
```

These files are already excluded by `.gitignore` (which excludes `secrets/`). Verify with:
```
git check-ignore -v secrets/mongo_password.txt
```
Expected output: `.gitignore:5:secrets/  secrets/mongo_password.txt`

---

## Task 2 — Update docker-compose containers to use Docker secrets

**Files:**
- Modify: `docker-compose.yml`

The `mongodb`, `redis`, and `rabbitmq` containers must use the new secret files for password initialization. The `secrets:` block at the bottom gets three new entries.

- [ ] **Step 1: Replace the `mongodb` service environment section**

Find (lines 24-26):
```yaml
    environment:
      MONGO_INITDB_ROOT_USERNAME: ApplyCore
      MONGO_INITDB_ROOT_PASSWORD: ${MONGO_PASSWORD}
```
Replace with:
```yaml
    environment:
      MONGO_INITDB_ROOT_USERNAME: ApplyCore
      MONGO_INITDB_ROOT_PASSWORD_FILE: /run/secrets/mongo_password
    secrets:
      - mongo_password
```

- [ ] **Step 2: Replace the `redis` service command and healthcheck**

Find (line 40):
```yaml
    command: redis-server --requirepass ${REDIS_PASSWORD}
```
Replace with:
```yaml
    command: sh -c 'exec redis-server --requirepass "$(cat /run/secrets/redis_password)"'
```

Find (line 46):
```yaml
      test: ["CMD-SHELL", "redis-cli -a $$REDIS_PASSWORD ping"]
```
Replace with:
```yaml
      test: ["CMD-SHELL", "redis-cli -a \"$(cat /run/secrets/redis_password)\" ping"]
```

Add a `secrets:` block to the redis service (after the healthcheck block):
```yaml
    secrets:
      - redis_password
```

- [ ] **Step 3: Replace the `rabbitmq` service `RABBITMQ_DEFAULT_PASS` env var**

Find (line 56):
```yaml
      RABBITMQ_DEFAULT_PASS: ${RABBITMQ_PASSWORD}
```
Replace with:
```yaml
      RABBITMQ_DEFAULT_PASS_FILE: /run/secrets/rabbitmq_password
```

Add a `secrets:` block to the rabbitmq service:
```yaml
    secrets:
      - rabbitmq_password
```

- [ ] **Step 4: Expand the `secrets:` block at the bottom of docker-compose.yml**

Find (lines 342-344):
```yaml
secrets:
  pg_password:
    file: ./secrets/pg_password.txt
```
Replace with:
```yaml
secrets:
  pg_password:
    file: ./secrets/pg_password.txt
  mongo_password:
    file: ./secrets/mongo_password.txt
  redis_password:
    file: ./secrets/redis_password.txt
  rabbitmq_password:
    file: ./secrets/rabbitmq_password.txt
```

- [ ] **Step 5: Validate the compose file**

```
docker compose config --quiet
```
Expected: no output (exit code 0). If there are YAML errors, fix indentation.

---

## Task 3 — Fix PostgreSQL passwords in 6 services (docker-compose)

**Files:**
- Modify: `docker-compose.yml`

Six services still use `Password=${POSTGRES_PASSWORD}` as an env var. Each must mount the `pg_password` Docker secret and use `Password_File=/run/secrets/pg_password` instead (Npgsql supports this natively — `identity-service` already uses this pattern).

- [ ] **Step 1: Fix `startup-registry-service` (line 135)**

Find:
```yaml
      - ConnectionStrings__Database=Host=postgres;Port=5432;Database=startup_registry_db;Username=ApplyCore;Password=${POSTGRES_PASSWORD}
```
Replace with:
```yaml
      - ConnectionStrings__Database=Host=postgres;Port=5432;Database=startup_registry_db;Username=ApplyCore;Password_File=/run/secrets/pg_password
```
Add `secrets:` block to the service (after `restart: unless-stopped`):
```yaml
    secrets:
      - pg_password
```

- [ ] **Step 2: Fix `incentive-program-service` (line 168)**

Find:
```yaml
      - ConnectionStrings__Database=Host=postgres;Port=5432;Database=incentive_programs;Username=ApplyCore;Password=${POSTGRES_PASSWORD}
```
Replace with:
```yaml
      - ConnectionStrings__Database=Host=postgres;Port=5432;Database=incentive_programs;Username=ApplyCore;Password_File=/run/secrets/pg_password
```
Add `secrets: [pg_password]` to the service.

- [ ] **Step 3: Fix `application-service` (line 201)**

Find:
```yaml
      - ConnectionStrings__Database=Host=postgres;Port=5432;Database=application_service_db;Username=ApplyCore;Password=${POSTGRES_PASSWORD}
```
Replace with:
```yaml
      - ConnectionStrings__Database=Host=postgres;Port=5432;Database=application_service_db;Username=ApplyCore;Password_File=/run/secrets/pg_password
```
Add `secrets: [pg_password]` to the service.

- [ ] **Step 4: Fix `evaluation-service` (line 238)**

Find:
```yaml
      - ConnectionStrings__Database=Host=postgres;Port=5432;Database=evaluation_service_db;Username=ApplyCore;Password=${POSTGRES_PASSWORD}
```
Replace with:
```yaml
      - ConnectionStrings__Database=Host=postgres;Port=5432;Database=evaluation_service_db;Username=ApplyCore;Password_File=/run/secrets/pg_password
```
Add `secrets: [pg_password]` to the service.

- [ ] **Step 5: Fix `disbursement-service` (line 271)**

Find:
```yaml
      - ConnectionStrings__Database=Host=postgres;Port=5432;Database=disbursement_service_db;Username=ApplyCore;Password=${POSTGRES_PASSWORD}
```
Replace with:
```yaml
      - ConnectionStrings__Database=Host=postgres;Port=5432;Database=disbursement_service_db;Username=ApplyCore;Password_File=/run/secrets/pg_password
```
Add `secrets: [pg_password]` to the service.

- [ ] **Step 6: Fix `notification-service` (line 311)**

Find:
```yaml
      - ConnectionStrings__Database=Host=postgres;Port=5432;Database=notification_service_db;Username=ApplyCore;Password=${POSTGRES_PASSWORD}
```
Replace with:
```yaml
      - ConnectionStrings__Database=Host=postgres;Port=5432;Database=notification_service_db;Username=ApplyCore;Password_File=/run/secrets/pg_password
```
Add `secrets: [pg_password]` to the service.

- [ ] **Step 7: Update `.env.example`**

`POSTGRES_PASSWORD` is no longer needed as an env var (now handled by the secret file). Update `.env.example`:

```
# Copy this file to .env and fill in values for local development.
# PostgreSQL password: create secrets/pg_password.txt with the password value.
# Other secrets: create secrets/mongo_password.txt, secrets/redis_password.txt, secrets/rabbitmq_password.txt

REDIS_PASSWORD=dev_redis_pw
RABBITMQ_USER=ApplyCore
RABBITMQ_PASSWORD=dev_rabbit_pw
MONGO_PASSWORD=dev_mongo_pw
JWT_SECRET=dev-jwt-secret-at-least-32-chars-long!!
ASPNETCORE_ENVIRONMENT=Development
```

- [ ] **Step 8: Validate compose**

```
docker compose config --quiet
```
Expected: exit code 0.

---

## Task 4 — Refactor MongoEventStore: assembly scanning

**Files:**
- Modify: `src/Services/ApplicationService/Infrastructure/EventStore/MongoEventStore.cs`
- Modify: `src/Services/ApplicationService/Api/Program.cs`

The static `EventTypeMap` dictionary requires manual update every time a new domain event is added. Replace it with assembly scanning at construction time.

- [ ] **Step 1: Replace `MongoEventStore.cs` content**

```csharp
using System.Reflection;
using System.Text.Json;
using MongoDB.Driver;
using SharedKernel.Domain;
using SharedKernel.Infrastructure;

namespace ApplicationService.Infrastructure.EventStore;

public sealed class MongoEventStore(IMongoDatabase database, Assembly domainAssembly) : IEventStore
{
    private readonly IMongoCollection<StoredEvent> _events =
        database.GetCollection<StoredEvent>("application_events");

    private readonly Dictionary<string, Type> _eventTypeMap =
        domainAssembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(DomainEvent)) && !t.IsAbstract)
            .ToDictionary(t => t.Name);

    public async Task AppendEventsAsync(string streamId, int expectedVersion,
        IEnumerable<DomainEvent> events, CancellationToken cancellationToken = default)
    {
        var eventList = events.ToList();
        var version = expectedVersion;

        var storedEvents = eventList.Select(e => new StoredEvent
        {
            StreamId = streamId,
            Version = ++version,
            EventType = e.EventType,
            Payload = JsonSerializer.Serialize(e, e.GetType()),
            OccurredAt = e.OccurredAt
        }).ToList();

        try
        {
            await _events.InsertManyAsync(storedEvents, cancellationToken: cancellationToken);
        }
        catch (MongoBulkWriteException ex) when (ex.WriteErrors.Any(e => e.Code == 11000))
        {
            throw new InvalidOperationException(
                $"Optimistic concurrency conflict on stream '{streamId}'.");
        }
    }

    public async Task<IReadOnlyList<DomainEvent>> ReadEventsAsync(string streamId,
        CancellationToken cancellationToken = default)
    {
        var filter = Builders<StoredEvent>.Filter.Eq(e => e.StreamId, streamId);
        var sort = Builders<StoredEvent>.Sort.Ascending(e => e.Version);
        var stored = await _events.Find(filter).Sort(sort).ToListAsync(cancellationToken);

        return stored.Select(Deserialize).ToList();
    }

    public async Task EnsureIndexesAsync(CancellationToken cancellationToken = default)
    {
        var indexModel = new CreateIndexModel<StoredEvent>(
            Builders<StoredEvent>.IndexKeys
                .Ascending(e => e.StreamId)
                .Ascending(e => e.Version),
            new CreateIndexOptions { Unique = true });
        await _events.Indexes.CreateOneAsync(indexModel, cancellationToken: cancellationToken);
    }

    private DomainEvent Deserialize(StoredEvent stored)
    {
        if (!_eventTypeMap.TryGetValue(stored.EventType, out var type))
            throw new InvalidOperationException($"Unknown event type: {stored.EventType}");
        return (DomainEvent)JsonSerializer.Deserialize(stored.Payload, type)!;
    }
}
```

- [ ] **Step 2: Update DI registration in `ApplicationService/Api/Program.cs`**

Find (line 62):
```csharp
builder.Services.AddSingleton<IEventStore, MongoEventStore>();
```
Replace with:
```csharp
builder.Services.AddSingleton<IEventStore>(sp =>
    new MongoEventStore(
        sp.GetRequiredService<IMongoDatabase>(),
        typeof(ApplicationService.Domain.Events.ApplicationSubmitted).Assembly));
```

- [ ] **Step 3: Build to verify no compilation errors**

```
dotnet build src/Services/ApplicationService/Api/Api.csproj --no-restore -c Debug
```
Expected: `Build succeeded. 0 Warning(s). 0 Error(s).`

---

## Task 5 — EvaluationCompletedFaultConsumer

**Files:**
- Create: `src/Services/ApplicationService/Application/Consumers/EvaluationCompletedFaultConsumer.cs`
- Modify: `src/Services/ApplicationService/Api/Program.cs`

When all MassTransit retries for `EvaluationCompletedIntegrationEvent` are exhausted, the aggregate must not stay stuck in `UnderEvaluation`. This consumer listens on the MassTransit fault topic and transitions the application to `EvaluationFailed`.

- [ ] **Step 1: Write the failing test first**

Create `tests/ApplicationService.Tests/Application/EvaluationCompletedFaultConsumerTests.cs`:

```csharp
using ApplicationService.Application.Commands.UpdateApplicationStatus;
using ApplicationService.Application.Consumers;
using EvaluationService.Contracts;
using FluentAssertions;
using MassTransit;
using MediatR;
using NSubstitute;
using SharedKernel.Application;

namespace ApplicationService.Tests.Application;

public class EvaluationCompletedFaultConsumerTests
{
    [Fact]
    public async Task Consume_Fault_SendsEvaluationFailedCommand()
    {
        var sender = Substitute.For<ISender>();
        var applicationId = Guid.NewGuid();

        sender.Send(Arg.Any<UpdateApplicationStatusCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        var consumer = new EvaluationCompletedFaultConsumer(sender);

        var faultMessage = Substitute.For<ConsumeContext<Fault<EvaluationCompletedIntegrationEvent>>>();
        var innerMessage = new EvaluationCompletedIntegrationEvent(
            Guid.NewGuid(), applicationId, "Approved", 90m, 50_000m, null, DateTimeOffset.UtcNow);
        var fault = Substitute.For<Fault<EvaluationCompletedIntegrationEvent>>();
        fault.Message.Returns(innerMessage);
        faultMessage.Message.Returns(fault);
        faultMessage.CancellationToken.Returns(CancellationToken.None);

        await consumer.Consume(faultMessage);

        await sender.Received(1).Send(
            Arg.Is<UpdateApplicationStatusCommand>(c =>
                c.ApplicationId == applicationId && c.NewStatus == "EvaluationFailed"),
            Arg.Any<CancellationToken>());
    }
}
```

- [ ] **Step 2: Run the test — expect compilation failure**

```
dotnet test tests/ApplicationService.Tests --no-build 2>&1 | head -20
```
Expected: compilation error — `EvaluationCompletedFaultConsumer` does not exist yet.

- [ ] **Step 3: Verify types compile (pre-check)**

Confirmed types:
- `UpdateApplicationStatusCommand(Guid ApplicationId, string NewStatus, decimal? ApprovedAmount = null, string? RejectionReason = null)` — `NewStatus` is correct
- `EvaluationCompletedIntegrationEvent(Guid EvaluationId, Guid ApplicationId, string Outcome, decimal Score, decimal? ApprovedAmount, string? Reason, DateTimeOffset CompletedAt)` — matches the test

- [ ] **Step 5: Create `EvaluationCompletedFaultConsumer.cs`**

```csharp
using ApplicationService.Application.Commands.UpdateApplicationStatus;
using EvaluationService.Contracts;
using MassTransit;
using MediatR;

namespace ApplicationService.Application.Consumers;

public sealed class EvaluationCompletedFaultConsumer(ISender sender)
    : IConsumer<Fault<EvaluationCompletedIntegrationEvent>>
{
    public async Task Consume(ConsumeContext<Fault<EvaluationCompletedIntegrationEvent>> context)
    {
        var applicationId = context.Message.Message.ApplicationId;
        await sender.Send(
            new UpdateApplicationStatusCommand(applicationId, "EvaluationFailed"),
            context.CancellationToken);
    }
}
```

- [ ] **Step 6: Register in `ApplicationService/Api/Program.cs`**

Find:
```csharp
    x.AddConsumer<EvaluationCompletedConsumer>();
    x.AddConsumer<DisbursementResultConsumer>();
```
Replace with:
```csharp
    x.AddConsumer<EvaluationCompletedConsumer>();
    x.AddConsumer<DisbursementResultConsumer>();
    x.AddConsumer<EvaluationCompletedFaultConsumer>();
```

- [ ] **Step 7: Run tests**

```
dotnet test tests/ApplicationService.Tests -v minimal
```
Expected: all tests pass including `EvaluationCompletedFaultConsumerTests`.

---

## Task 6 — SharedKernel resilience extensions

**Files:**
- Modify: `src/SharedKernel/SharedKernel.csproj`
- Create: `src/SharedKernel/Resilience/ResilienceExtensions.cs`

HTTP clients across the platform need retry + circuit breaker. DB pipelines need retry on transient exceptions. Both are centralised here so every service adds one call.

- [ ] **Step 1: Add NuGet packages to `SharedKernel.csproj`**

In the `<ItemGroup>` with other `PackageReference` entries, add:
```xml
<PackageReference Include="Microsoft.Extensions.Http.Resilience" Version="9.0.0" />
<PackageReference Include="Microsoft.Extensions.Resilience" Version="9.0.0" />
```

- [ ] **Step 2: Restore packages**

```
dotnet restore src/SharedKernel/SharedKernel.csproj
```
Expected: `Restore succeeded.`

- [ ] **Step 3: Create `ResilienceExtensions.cs`**

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly;
using Polly.Retry;

namespace SharedKernel.Resilience;

public static class ResilienceExtensions
{
    /// <summary>
    /// Registers a named HttpClient with standard retry (3x exponential) and circuit breaker (5 failures / 30s → open 15s).
    /// </summary>
    public static IHttpClientBuilder AddApplyCoreHttpClient<TClient>(
        this IServiceCollection services) where TClient : class =>
        services.AddHttpClient<TClient>()
            .AddStandardResilienceHandler(opt =>
            {
                opt.Retry.MaxRetryAttempts = 3;
                opt.Retry.Delay = TimeSpan.FromSeconds(1);
                opt.Retry.BackoffType = DelayBackoffType.Exponential;
                opt.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
                opt.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(15);
            });

    /// <summary>
    /// Registers a "database" resilience pipeline: 3 retries, exponential backoff, on SocketException / TimeoutException.
    /// Inject ResiliencePipelineProvider&lt;string&gt; and call .GetPipeline("database").
    /// </summary>
    public static IServiceCollection AddApplyCoreResiliencePipelines(
        this IServiceCollection services) =>
        services.AddResiliencePipeline("database", builder =>
            builder.AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = 3,
                BackoffType = DelayBackoffType.Exponential,
                Delay = TimeSpan.FromSeconds(1),
                ShouldHandle = new PredicateBuilder()
                    .Handle<System.Net.Sockets.SocketException>()
                    .Handle<TimeoutException>()
            }));
}
```

- [ ] **Step 4: Build SharedKernel**

```
dotnet build src/SharedKernel/SharedKernel.csproj --no-restore -c Debug
```
Expected: `Build succeeded. 0 Error(s).`

---

## Task 7 — MassTransit retry policy in 6 services

**Files:**
- Modify: `src/Services/ApplicationService/Api/Program.cs`
- Modify: `src/Services/StartupRegistryService/Api/Program.cs`
- Modify: `src/Services/IncentiveProgramService/Api/Program.cs`
- Modify: `src/Services/EvaluationService/Api/Program.cs`
- Modify: `src/Services/DisbursementService/Api/Program.cs`
- Modify: `src/Services/NotificationService/Api/Program.cs`

Each service's `UsingRabbitMq` block needs `cfg.UseMessageRetry(...)` before `cfg.ConfigureEndpoints(ctx)`. When all retries are exhausted, MassTransit automatically routes the message to `<consumer-name>_error` queue — no code change needed in consumers.

- [ ] **Step 1: Update `ApplicationService/Api/Program.cs`**

Find:
```csharp
    x.UsingRabbitMq((ctx, cfg) =>
    {
        cfg.Host(builder.Configuration["RabbitMq:Host"], builder.Configuration["RabbitMq:VHost"], h =>
        {
            h.Username(builder.Configuration["RabbitMq:User"]!);
            h.Password(builder.Configuration["RabbitMq:Password"]!);
        });
        cfg.ConfigureEndpoints(ctx);
    });
```
Replace with:
```csharp
    x.UsingRabbitMq((ctx, cfg) =>
    {
        cfg.Host(builder.Configuration["RabbitMq:Host"], builder.Configuration["RabbitMq:VHost"], h =>
        {
            h.Username(builder.Configuration["RabbitMq:User"]!);
            h.Password(builder.Configuration["RabbitMq:Password"]!);
        });
        cfg.UseMessageRetry(r =>
        {
            r.Immediate(3);
            r.Interval(2, TimeSpan.FromSeconds(5));
        });
        cfg.ConfigureEndpoints(ctx);
    });
```

- [ ] **Step 2: Apply the same change to the remaining 5 services**

In each file, find the `x.UsingRabbitMq((ctx, cfg) =>` block and insert:
```csharp
        cfg.UseMessageRetry(r =>
        {
            r.Immediate(3);
            r.Interval(2, TimeSpan.FromSeconds(5));
        });
```
immediately before `cfg.ConfigureEndpoints(ctx);`.

Files: `StartupRegistryService/Api/Program.cs`, `IncentiveProgramService/Api/Program.cs`, `EvaluationService/Api/Program.cs`, `DisbursementService/Api/Program.cs`, `NotificationService/Api/Program.cs`.

- [ ] **Step 3: Build entire solution**

```
dotnet build ApplyCore.sln --no-restore -c Debug
```
Expected: `Build succeeded. 0 Error(s).`

---

## Task 8 — Unit test: SubmitEvaluationHandler

**Files:**
- Create: `tests/EvaluationService.Tests/Application/SubmitEvaluationHandlerTests.cs`
- Modify: `tests/EvaluationService.Tests/EvaluationService.Tests.csproj` (add Application project reference if missing)

- [ ] **Step 1: Check `EvaluationService.Tests.csproj` for Application project reference**

Open the file and verify it references `../../src/Services/EvaluationService/Application/Application.csproj`. If missing, add:
```xml
<ProjectReference Include="..\..\src\Services\EvaluationService\Application\Application.csproj" />
```

- [ ] **Step 2: Write the test**

```csharp
using EvaluationService.Application.Abstractions;
using EvaluationService.Application.Commands.SubmitEvaluation;
using EvaluationService.Domain.Aggregates;
using EvaluationService.Domain.ValueObjects;
using FluentAssertions;
using MassTransit;
using NSubstitute;

namespace EvaluationService.Tests.Application;

public class SubmitEvaluationHandlerTests
{
    private readonly IEvaluationRepository _repository = Substitute.For<IEvaluationRepository>();
    private readonly IPublishEndpoint _publisher = Substitute.For<IPublishEndpoint>();

    [Fact]
    public async Task Handle_ValidApproval_SavesAndPublishes()
    {
        var evaluationCase = EvaluationCase.Open(Guid.NewGuid());
        _repository.FindByIdAsync(evaluationCase.Id, Arg.Any<CancellationToken>())
            .Returns(evaluationCase);

        var handler = new SubmitEvaluationHandler(_repository, _publisher);
        var result = await handler.Handle(
            new SubmitEvaluationCommand(evaluationCase.Id, "Approved", 88m, 50_000m),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _repository.Received(1).SaveAsync(evaluationCase, Arg.Any<CancellationToken>());
        await _publisher.Received(1).Publish(Arg.Any<EvaluationService.Contracts.EvaluationCompletedIntegrationEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_EvaluationNotFound_ReturnsFailure()
    {
        _repository.FindByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((EvaluationCase?)null);

        var handler = new SubmitEvaluationHandler(_repository, _publisher);
        var result = await handler.Handle(
            new SubmitEvaluationCommand(Guid.NewGuid(), "Approved", 80m, 40_000m),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        await _publisher.DidNotReceive().Publish(Arg.Any<object>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_InvalidOutcome_ReturnsFailure()
    {
        var evaluationCase = EvaluationCase.Open(Guid.NewGuid());
        _repository.FindByIdAsync(evaluationCase.Id, Arg.Any<CancellationToken>())
            .Returns(evaluationCase);

        var handler = new SubmitEvaluationHandler(_repository, _publisher);
        var result = await handler.Handle(
            new SubmitEvaluationCommand(evaluationCase.Id, "InvalidOutcome", 50m),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
    }
}
```

- [ ] **Step 3: Run the tests**

```
dotnet test tests/EvaluationService.Tests -v minimal
```
Expected: all pass.

---

## Task 9 — Unit tests: ApplicationService consumers

**Files:**
- Modify: `tests/ApplicationService.Tests/ApplicationService.Tests.csproj`
- Create: `tests/ApplicationService.Tests/Application/EvaluationCompletedConsumerTests.cs`
- Create: `tests/ApplicationService.Tests/Application/DisbursementResultConsumerTests.cs`

- [ ] **Step 1: Add MassTransit.Testing to `ApplicationService.Tests.csproj`**

Add in the `<ItemGroup>` with package references:
```xml
<PackageReference Include="MassTransit.Testing" Version="8.4.1" />
<PackageReference Include="Microsoft.Extensions.DependencyInjection" Version="9.0.4" />
```

- [ ] **Step 2: Create `EvaluationCompletedConsumerTests.cs`**

```csharp
using ApplicationService.Application.Commands.UpdateApplicationStatus;
using ApplicationService.Application.Consumers;
using EvaluationService.Contracts;
using FluentAssertions;
using MassTransit;
using MediatR;
using NSubstitute;
using SharedKernel.Application;
using SharedKernel.Observability;

namespace ApplicationService.Tests.Application;

public class EvaluationCompletedConsumerTests : IDisposable
{
    private readonly ISender _sender = Substitute.For<ISender>();
    private readonly BusinessMetrics _metrics = new();

    [Fact]
    public async Task Consume_ApprovedOutcome_SendsApprovedCommand()
    {
        _sender.Send(Arg.Any<UpdateApplicationStatusCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        var consumer = new EvaluationCompletedConsumer(_sender, _metrics);
        var context = Substitute.For<ConsumeContext<EvaluationCompletedIntegrationEvent>>();
        var applicationId = Guid.NewGuid();
        context.Message.Returns(new EvaluationCompletedIntegrationEvent(
            Guid.NewGuid(), applicationId, "Approved", 90m, 50_000m, null, DateTimeOffset.UtcNow));
        context.CancellationToken.Returns(CancellationToken.None);

        await consumer.Consume(context);

        await _sender.Received(1).Send(
            Arg.Is<UpdateApplicationStatusCommand>(c =>
                c.ApplicationId == applicationId && c.NewStatus == "Approved"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Consume_RejectedOutcome_SendsRejectedCommandAndRecordsMetric()
    {
        _sender.Send(Arg.Any<UpdateApplicationStatusCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        var consumer = new EvaluationCompletedConsumer(_sender, _metrics);
        var context = Substitute.For<ConsumeContext<EvaluationCompletedIntegrationEvent>>();
        context.Message.Returns(new EvaluationCompletedIntegrationEvent(
            Guid.NewGuid(), Guid.NewGuid(), "Rejected", 30m, null, "Score below threshold", DateTimeOffset.UtcNow));
        context.CancellationToken.Returns(CancellationToken.None);

        await consumer.Consume(context);

        await _sender.Received(1).Send(
            Arg.Is<UpdateApplicationStatusCommand>(c => c.NewStatus == "Rejected"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Consume_CommandFailure_ThrowsInvalidOperationException()
    {
        _sender.Send(Arg.Any<UpdateApplicationStatusCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure("Application not found."));

        var consumer = new EvaluationCompletedConsumer(_sender, _metrics);
        var context = Substitute.For<ConsumeContext<EvaluationCompletedIntegrationEvent>>();
        context.Message.Returns(new EvaluationCompletedIntegrationEvent(
            Guid.NewGuid(), Guid.NewGuid(), "Approved", 90m, 50_000m, null, DateTimeOffset.UtcNow));
        context.CancellationToken.Returns(CancellationToken.None);

        var act = async () => await consumer.Consume(context);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Application not found.");
    }

    public void Dispose() => _metrics.Dispose();
}
```

> **Verified:** `UpdateApplicationStatusCommand(Guid ApplicationId, string NewStatus, decimal? ApprovedAmount = null, string? RejectionReason = null)` — property name `NewStatus` is correct.

- [ ] **Step 3: Create `DisbursementResultConsumerTests.cs`**

```csharp
using ApplicationService.Application.Commands.UpdateApplicationStatus;
using ApplicationService.Application.Consumers;
using DisbursementService.Contracts;
using FluentAssertions;
using MassTransit;
using MediatR;
using NSubstitute;
using SharedKernel.Application;

namespace ApplicationService.Tests.Application;

public class DisbursementResultConsumerTests
{
    private readonly ISender _sender = Substitute.For<ISender>();

    [Fact]
    public async Task Consume_FailedDisbursement_SendsDisbursementFailedCommand()
    {
        _sender.Send(Arg.Any<UpdateApplicationStatusCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        var consumer = new DisbursementResultConsumer(_sender);
        var context = Substitute.For<ConsumeContext<DisbursementFailedIntegrationEvent>>();
        var applicationId = Guid.NewGuid();
        context.Message.Returns(new DisbursementFailedIntegrationEvent(
            Guid.NewGuid(), applicationId, "Bank transfer failed.", DateTimeOffset.UtcNow));
        context.CancellationToken.Returns(CancellationToken.None);

        await consumer.Consume(context);

        await _sender.Received(1).Send(
            Arg.Is<UpdateApplicationStatusCommand>(c =>
                c.ApplicationId == applicationId && c.NewStatus == "DisbursementFailed"),
            Arg.Any<CancellationToken>());
    }
}
```

> **Verified:** `DisbursementFailedIntegrationEvent(Guid DisbursementId, Guid ApplicationId, string Reason, DateTimeOffset FailedAt)` — constructor matches the test above.

- [ ] **Step 4: Run tests**

```
dotnet test tests/ApplicationService.Tests -v minimal
```
Expected: all tests pass.

---

## Task 10 — Unit test: NotificationService missing consumers

**Files:**
- Modify: `tests/NotificationService.Tests/NotificationService.Tests.csproj`
- Create: `tests/NotificationService.Tests/Application/EvaluationCompletedNotificationConsumerTests.cs`

- [ ] **Step 1: Add MassTransit.Testing to `NotificationService.Tests.csproj`**

The current `.csproj` has `MassTransit` but not `MassTransit.Testing`. Add:
```xml
<PackageReference Include="MassTransit.Testing" Version="8.4.1" />
```

- [ ] **Step 2: Create `EvaluationCompletedNotificationConsumerTests.cs`**

```csharp
using EvaluationService.Contracts;
using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using NotificationService.Application.Consumers;
using NotificationService.Infrastructure.Persistence;
using NSubstitute;

namespace NotificationService.Tests.Application;

public class EvaluationCompletedNotificationConsumerTests : IAsyncLifetime
{
    private ServiceProvider _provider = null!;
    private ITestHarness _harness = null!;

    public async Task InitializeAsync()
    {
        var outbox = Substitute.For<IOutboxRepository>();
        _provider = new ServiceCollection()
            .AddSingleton(outbox)
            .AddMassTransitTestHarness(x =>
                x.AddConsumer<EvaluationCompletedNotificationConsumer>())
            .BuildServiceProvider(true);

        _harness = _provider.GetRequiredService<ITestHarness>();
        await _harness.Start();
    }

    public async Task DisposeAsync()
    {
        await _harness.Stop();
        await _provider.DisposeAsync();
    }

    [Fact]
    public async Task Consume_ApprovedEvaluation_WritesApprovalNotificationToOutbox()
    {
        var outbox = _provider.GetRequiredService<IOutboxRepository>();

        await _harness.Bus.Publish(new EvaluationCompletedIntegrationEvent(
            Guid.NewGuid(), Guid.NewGuid(), "Approved", 90m, 50_000m, null, DateTimeOffset.UtcNow));

        (await _harness.Consumed.Any<EvaluationCompletedIntegrationEvent>()).Should().BeTrue();

        await outbox.Received(1).EnqueueAsync(
            Arg.Is<OutboxMessage>(m =>
                m.NotificationType == "EvaluationCompleted" &&
                m.Subject.Contains("approved")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Consume_RejectedEvaluation_WritesRejectionNotificationToOutbox()
    {
        var outbox = _provider.GetRequiredService<IOutboxRepository>();

        await _harness.Bus.Publish(new EvaluationCompletedIntegrationEvent(
            Guid.NewGuid(), Guid.NewGuid(), "Rejected", 25m, null, "Below minimum score", DateTimeOffset.UtcNow));

        (await _harness.Consumed.Any<EvaluationCompletedIntegrationEvent>()).Should().BeTrue();

        await outbox.Received(1).EnqueueAsync(
            Arg.Is<OutboxMessage>(m => m.NotificationType == "EvaluationCompleted"),
            Arg.Any<CancellationToken>());
    }
}
```

> **Note:** `EvaluationCompletedIntegrationEvent` constructor parameters — verify against `src/Services/EvaluationService/Contracts/`. The `Subject` contains "approved" (lowercase) based on the consumer code: `"Congratulations! Your application has been approved"`.

- [ ] **Step 3: Run tests**

```
dotnet test tests/NotificationService.Tests -v minimal
```
Expected: all 3 tests pass (1 existing + 2 new).

---

## Task 11 — Integration test infrastructure + MongoEventStore tests

**Files:**
- Modify: `tests/ApplicationService.Tests/ApplicationService.Tests.csproj`
- Create: `tests/ApplicationService.Tests/Integration/MongoContainerFixture.cs`
- Create: `tests/ApplicationService.Tests/Integration/MongoEventStoreTests.cs`

- [ ] **Step 1: Add Testcontainers packages to `ApplicationService.Tests.csproj`**

Add to the existing `<ItemGroup>` with package references:
```xml
<PackageReference Include="Testcontainers.MongoDb" Version="3.11.0" />
<PackageReference Include="Testcontainers.PostgreSql" Version="3.11.0" />
<PackageReference Include="coverlet.collector" Version="6.0.4">
  <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
  <PrivateAssets>all</PrivateAssets>
</PackageReference>
```

Also add the Infrastructure project reference (needed by the repository integration test in Task 12):
```xml
<ProjectReference Include="..\..\src\Services\ApplicationService\Infrastructure\Infrastructure.csproj" />
```

- [ ] **Step 2: Create `MongoContainerFixture.cs`**

```csharp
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
```

- [ ] **Step 3: Create `MongoEventStoreTests.cs`**

```csharp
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
```

- [ ] **Step 4: Run integration tests**

```
dotnet test tests/ApplicationService.Tests --filter "Category=Integration" -v minimal
```
Expected: 4 tests pass (Docker must be running — Testcontainers pulls `mongo:7` automatically on first run).

---

## Task 12 — Integration test: ApplicationReadRepository

**Files:**
- Create: `tests/ApplicationService.Tests/Integration/PostgresContainerFixture.cs`
- Create: `tests/ApplicationService.Tests/Integration/ApplicationReadRepositoryTests.cs`

- [ ] **Step 1: Create `PostgresContainerFixture.cs`**

```csharp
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
```

- [ ] **Step 2: Create `ApplicationReadRepositoryTests.cs`**

```csharp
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
```

- [ ] **Step 3: Run integration tests**

```
dotnet test tests/ApplicationService.Tests --filter "Category=Integration" -v minimal
```
Expected: 6 tests pass (4 from Task 11 + 2 new).

---

## Task 13 — Integration test: IdentityService UserRepository

**Files:**
- Modify: `tests/IdentityService.Tests/IdentityService.Tests.csproj`
- Create: `tests/IdentityService.Tests/Integration/PostgresContainerFixture.cs`
- Create: `tests/IdentityService.Tests/Integration/UserRepositoryTests.cs`

- [ ] **Step 1: Update `IdentityService.Tests.csproj`**

Add packages and the Infrastructure project reference:
```xml
<PackageReference Include="Testcontainers.PostgreSql" Version="3.11.0" />
<PackageReference Include="coverlet.collector" Version="6.0.4">
  <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
  <PrivateAssets>all</PrivateAssets>
</PackageReference>
<ProjectReference Include="..\..\src\Services\IdentityService\Infrastructure\Infrastructure.csproj" />
```

- [ ] **Step 2: Create `PostgresContainerFixture.cs`**

```csharp
using Testcontainers.PostgreSql;

namespace IdentityService.Tests.Integration;

[CollectionDefinition("Postgres")]
public class PostgresCollection : ICollectionFixture<PostgresContainerFixture> { }

public sealed class PostgresContainerFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public Task InitializeAsync() => _container.StartAsync();
    public Task DisposeAsync() => _container.DisposeAsync().AsTask();
}
```

- [ ] **Step 3: Verify class names**

Check `src/Services/IdentityService/Infrastructure/Persistence/` to confirm `UserRepository` and `IdentityDbContext` exist with those names before running the test.

- [ ] **Step 4: Create `UserRepositoryTests.cs`**

```csharp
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
```

- [ ] **Step 5: Run integration tests**

```
dotnet test tests/IdentityService.Tests --filter "Category=Integration" -v minimal
```
Expected: 3 tests pass (Docker must be running).

---

## Task 14 — Azure DevOps CI/CD pipeline

**Files:**
- Create: `azure-pipelines.yml`

- [ ] **Step 1: Create `azure-pipelines.yml`**

```yaml
trigger:
  branches:
    include:
      - master
      - main
  paths:
    exclude:
      - docs/**
      - '*.md'

pr:
  branches:
    include:
      - master
      - main

variables:
  buildConfiguration: 'Release'
  dotnetVersion: '9.x'

stages:

  # ──────────────────────────────────────────────
  - stage: Build
    displayName: 'Build'
    jobs:
      - job: BuildSolution
        displayName: 'Restore & Build'
        pool:
          vmImage: ubuntu-latest
        steps:
          - task: UseDotNet@2
            inputs:
              version: $(dotnetVersion)

          - script: dotnet restore ApplyCore.sln
            displayName: 'dotnet restore'

          - script: dotnet build ApplyCore.sln --no-restore -c $(buildConfiguration)
            displayName: 'dotnet build'

          - task: PublishPipelineArtifact@1
            inputs:
              targetPath: '$(Build.SourcesDirectory)'
              artifact: 'source'

  # ──────────────────────────────────────────────
  - stage: Test
    displayName: 'Test'
    dependsOn: Build
    jobs:

      - job: UnitTests
        displayName: 'Unit Tests'
        pool:
          vmImage: ubuntu-latest
        steps:
          - task: UseDotNet@2
            inputs:
              version: $(dotnetVersion)

          - script: dotnet restore ApplyCore.sln
            displayName: 'dotnet restore'

          - script: |
              dotnet test ApplyCore.sln \
                --no-restore \
                --filter "Category!=Integration" \
                --logger "trx;LogFileName=unit-results.trx" \
                --results-directory $(Agent.TempDirectory)/TestResults
            displayName: 'Run unit tests'
            env:
              JWT_SECRET: $(JWT_SECRET)

          - task: PublishTestResults@2
            condition: always()
            inputs:
              testResultsFormat: 'VSTest'
              testResultsFiles: '$(Agent.TempDirectory)/TestResults/*.trx'
              testRunTitle: 'Unit Tests'

      - job: IntegrationTests
        displayName: 'Integration Tests'
        pool:
          vmImage: ubuntu-latest
        steps:
          - task: UseDotNet@2
            inputs:
              version: $(dotnetVersion)

          - script: dotnet restore ApplyCore.sln
            displayName: 'dotnet restore'

          - script: |
              dotnet test ApplyCore.sln \
                --no-restore \
                --filter "Category=Integration" \
                --logger "trx;LogFileName=integration-results.trx" \
                --results-directory $(Agent.TempDirectory)/TestResults \
                --collect "XPlat Code Coverage" \
                -- DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Format=cobertura
            displayName: 'Run integration tests'
            env:
              DOCKER_HOST: unix:///var/run/docker.sock

          - task: PublishTestResults@2
            condition: always()
            inputs:
              testResultsFormat: 'VSTest'
              testResultsFiles: '$(Agent.TempDirectory)/TestResults/*.trx'
              testRunTitle: 'Integration Tests'

          - task: PublishCodeCoverageResults@2
            condition: succeededOrFailed()
            inputs:
              summaryFileLocation: '$(Agent.TempDirectory)/TestResults/**/coverage.cobertura.xml'
              failIfCoverageEmpty: false

  # ──────────────────────────────────────────────
  - stage: SecurityScan
    displayName: 'Security Scan'
    dependsOn: Build
    jobs:
      - job: VulnerabilityCheck
        displayName: 'Check vulnerable packages'
        pool:
          vmImage: ubuntu-latest
        steps:
          - task: UseDotNet@2
            inputs:
              version: $(dotnetVersion)

          - script: dotnet restore ApplyCore.sln
            displayName: 'dotnet restore'

          - script: |
              dotnet list ApplyCore.sln package --vulnerable --include-transitive 2>&1 | tee $(Build.ArtifactStagingDirectory)/vulnerability-report.txt
              if grep -q "has the following vulnerable packages" $(Build.ArtifactStagingDirectory)/vulnerability-report.txt; then
                echo "##vso[task.logissue type=error]Vulnerable NuGet packages detected. See vulnerability-report.txt artifact."
                exit 1
              fi
            displayName: 'Scan for vulnerable packages'

          - task: PublishPipelineArtifact@1
            condition: always()
            inputs:
              targetPath: '$(Build.ArtifactStagingDirectory)/vulnerability-report.txt'
              artifact: 'vulnerability-report'
```

- [ ] **Step 2: Create Variable Group in Azure DevOps (manual step)**

In Azure DevOps → Pipelines → Library → Variable Groups, create a group named `ApplyCore-dev` with these secret variables:
```
JWT_SECRET          = <any 32+ char string for dev>
POSTGRES_PASSWORD   = <used only in pipeline if needed>
MONGO_PASSWORD      = dev_mongo_pw
REDIS_PASSWORD      = dev_redis_pw
RABBITMQ_PASSWORD   = dev_rabbit_pw
RABBITMQ_USER       = ApplyCore
```

Link the variable group to the pipeline in Azure DevOps UI (Edit pipeline → Variables → Variable groups → Link variable group).

- [ ] **Step 3: Verify YAML is valid**

```
dotnet tool install --global microsoft.azure.pipelines.linter 2>/dev/null; true
```
If that doesn't work, paste `azure-pipelines.yml` into the Azure DevOps pipeline editor — it will validate syntax automatically.

- [ ] **Step 4: Final solution build**

```
dotnet build ApplyCore.sln -c Release --no-restore
```
Expected: `Build succeeded. 0 Error(s).`

- [ ] **Step 5: Run all unit tests locally to confirm nothing is broken**

```
dotnet test ApplyCore.sln --filter "Category!=Integration" -v minimal
```
Expected: all pass.

---

## Verification Summary

After completing all tasks, verify:

| Check | Command |
|-------|---------|
| docker-compose is valid | `docker compose config --quiet` |
| Full build passes | `dotnet build ApplyCore.sln -c Release` |
| Unit tests pass | `dotnet test ApplyCore.sln --filter "Category!=Integration"` |
| Integration tests pass | `dotnet test ApplyCore.sln --filter "Category=Integration"` (needs Docker) |
| No secret files tracked | `git status secrets/` — should show only `pg_password.txt` if previously tracked |
