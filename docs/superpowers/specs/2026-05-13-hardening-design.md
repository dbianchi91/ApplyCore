# Hardening Design — CI/CD, Test Coverage, Resilience, Secrets, Registry, Compensation

**Date:** 2026-05-13  
**Scope:** Resolve all critical and medium issues identified in the best-practices analysis  
**Approach:** SharedKernel-first (B) + staged pipeline from (C)  

---

## 1. CI/CD Pipeline (Azure DevOps)

**File:** `azure-pipelines.yml` at repository root

**Trigger:** push to `master`/`main`, and all pull requests

### Stages

| Stage | Jobs | Parallelism |
|-------|------|-------------|
| Build | restore + build Release | single job |
| Test | Unit Tests / Integration Tests | parallel |
| SecurityScan | vulnerable packages check | single job |

**Build Stage**
- `dotnet restore ApplyCore.sln`
- `dotnet build ApplyCore.sln --no-restore -c Release`
- Publishes build artifacts for downstream stages

**Test Stage — Unit job**
- `dotnet test --filter "Category=Unit"` across all test projects
- No Docker required
- Publishes JUnit XML results to Azure DevOps

**Test Stage — Integration job**
- `dotnet test --filter "Category=Integration"`
- Requires Docker (Testcontainers pulls images automatically)
- Coverlet collects coverage in Cobertura format
- Publishes coverage report to Azure DevOps Code Coverage tab

**SecurityScan Stage**
- `dotnet list package --vulnerable --include-transitive`
- Fails the pipeline if any CVE is found
- Produces a report artifact with the vulnerability list

**Variable Group `ApplyCore-dev`**
- Secret variables: `JWT_SECRET`, `POSTGRES_PASSWORD`, `MONGO_PASSWORD`, `REDIS_PASSWORD`, `RABBITMQ_PASSWORD`, `RABBITMQ_USER`
- In production: Variable Group linked to Azure Key Vault
- Locally: `.env` file (already gitignored)

---

## 2. Test Strategy

### Unit Tests (extended)

Pattern: NSubstitute mocks, AAA layout, `[Trait("Category", "Unit")]` on every test class.

New test files to add (handler/consumer tests missing today):

| Project | File | What it covers |
|---------|------|----------------|
| `EvaluationService.Tests` | `Application/EvaluateApplicationHandlerTests.cs` | happy path + domain failure |
| `NotificationService.Tests` | `Application/NotificationConsumerTests.cs` | consume + send notification |
| `ApplicationService.Tests` | `Application/EvaluationCompletedConsumerTests.cs` | approved + rejected outcomes |
| `ApplicationService.Tests` | `Application/DisbursementResultConsumerTests.cs` | failed disbursement flow |

### Integration Tests (new — Testcontainers)

**Shared base in `SharedKernel.Tests/Integration/`:**

```
IntegrationTestBase.cs         — abstract base, IAsyncLifetime
PostgresContainerFixture.cs    — PostgreSqlContainer (npgsql/postgresql:16-alpine)
MongoContainerFixture.cs       — MongoDbContainer (mongo:7)
RabbitMqContainerFixture.cs    — RabbitMqContainer (rabbitmq:3.13-management-alpine)
```

Containers start **once per collection** (`ICollectionFixture<T>`), not per test. Connection strings are injected as `IConfiguration` overrides.

**New integration test files:**

| Project | File | Container | What it covers |
|---------|------|-----------|----------------|
| `ApplicationService.Tests` | `Integration/MongoEventStoreTests.cs` | Mongo | AppendEvents, ReadEvents, optimistic concurrency conflict |
| `ApplicationService.Tests` | `Integration/ApplicationRepositoryTests.cs` | Postgres | SaveAsync, load via read model |
| `IdentityService.Tests` | `Integration/UserRepositoryTests.cs` | Postgres | unique email constraint |

**Coverage target:** ≥70% on Domain + Application layers. Infrastructure layers measured but not gated.

**NuGet packages to add to test projects:**
- `Testcontainers.PostgreSql`
- `Testcontainers.MongoDb`
- `Testcontainers.RabbitMq`
- `coverlet.collector`

---

## 3. Resilience (Polly + MassTransit)

### HTTP Resilience — SharedKernel

**Package:** `Microsoft.Extensions.Http.Resilience` (Polly 8, ships with .NET 9)  
**Location:** `SharedKernel/Resilience/ResilienceExtensions.cs`

Extension method `AddApplyCoreHttpClient<T>(this IServiceCollection services, string name)`:
- Retry: 3 attempts, exponential backoff (1s → 2s → 4s), on 5xx and timeout
- Circuit Breaker: opens after 5 consecutive failures in 30s, stays open 15s

### Database Resilience — SharedKernel

**Location:** `SharedKernel/Resilience/DatabaseResiliencePipeline.cs`

`IResiliencePipelineProvider<string>` registered with key `"database"`:
- Retry: 3 attempts, exponential backoff, on `SocketException`, `TimeoutException`, `MongoConnectionException`

Repository classes that need it inject `ResiliencePipelineProvider` and wrap persistence calls explicitly.

### MassTransit — Retry + Dead-Letter Queue

**Location:** centralised in each service's `Program.cs` `AddApplyCoreMassTransit()` call

Retry policy added to `UsingRabbitMq` configuration:
```
Immediate retry: 3 attempts
Interval retry:  2 attempts, 5s interval
On exhaustion:   message moved to error queue automatically by MassTransit
```

Error queue naming follows MassTransit convention: `<consumer-name>_error`
- `EvaluationCompletedConsumer` → `evaluation-completed_error`
- `DisbursementResultConsumer`  → `disbursement-result_error`

No changes to consumer code required.

### Fault Consumer — Saga Compensation

**New file:** `ApplicationService.Application/Consumers/EvaluationCompletedFaultConsumer.cs`

Implements `IConsumer<Fault<EvaluationCompletedIntegrationEvent>>`. When all MassTransit retries are exhausted, publishes `UpdateApplicationStatusCommand(applicationId, "EvaluationFailed")` so the aggregate never stays stuck in `UnderEvaluation`.

---

## 4. Secrets Management

### docker-compose.yml

Add four new secrets to the `secrets:` block at the bottom of `docker-compose.yml`:
```yaml
secrets:
  pg_password:        { file: ./secrets/pg_password.txt }
  mongo_password:     { file: ./secrets/mongo_password.txt }
  redis_password:     { file: ./secrets/redis_password.txt }
  rabbitmq_password:  { file: ./secrets/rabbitmq_password.txt }
```

For each of the 5 services using `Password=${POSTGRES_PASSWORD}`:
- Mount the `pg_password` secret
- Change env var to `Password_File=/run/secrets/pg_password`

For MongoDB (`ConnectionStrings__MongoDb`):
- Mount `mongo_password` secret
- In each service `Program.cs`, read the password at startup: `File.ReadAllText("/run/secrets/mongo_password").Trim()` and inject it into the connection string before registering MongoDB
- No library change needed — standard .NET file I/O

For Redis (`redis-server --requirepass`):
- Mount `redis_password` secret, use `--requirepass-file /run/secrets/redis_password` (Redis 7.2+)

For RabbitMQ:
- Mount `rabbitmq_password` secret, use `RABBITMQ_DEFAULT_PASS_FILE=/run/secrets/rabbitmq_password`

**New secrets files (gitignored, dev values):**
```
secrets/mongo_password.txt    → dev_mongo_password
secrets/redis_password.txt    → dev_redis_password
secrets/rabbitmq_password.txt → dev_rabbitmq_password
```

**`.env.example` updated** with new placeholder keys.

---

## 5. Event Type Registry Refactor

**File:** `ApplicationService.Infrastructure/EventStore/MongoEventStore.cs`

Replace the static `Dictionary<string, Type>` with assembly scanning at construction time:

```csharp
public MongoEventStore(IMongoDatabase database, Assembly domainAssembly)
{
    _events = database.GetCollection<StoredEvent>("application_events");
    _eventTypeMap = domainAssembly
        .GetTypes()
        .Where(t => t.IsSubclassOf(typeof(DomainEvent)) && !t.IsAbstract)
        .ToDictionary(t => t.Name);
}
```

The `domainAssembly` parameter is `typeof(ApplicationSubmitted).Assembly`, registered in DI from `Program.cs`. This keeps the class testable and decoupled from global reflection.

No other changes to `AppendEventsAsync` or `ReadEventsAsync`.

---

## 6. Saga Compensation (Summary)

Covered by two mechanisms working together:
1. **MassTransit retry** (Section 3) handles transient failures without touching consumer code
2. **`EvaluationCompletedFaultConsumer`** (Section 3) handles permanent failures by transitioning the aggregate to `EvaluationFailed` state

The `DisbursementResultConsumer` already handles its own failure case (it calls `UpdateApplicationStatusCommand` with `"DisbursementFailed"`), so no fault consumer needed there — the existing retry policy is sufficient.

---

## Files Changed / Created

### New files
| Path | Description |
|------|-------------|
| `azure-pipelines.yml` | Azure DevOps pipeline |
| `SharedKernel/Resilience/ResilienceExtensions.cs` | HTTP resilience extension |
| `SharedKernel/Resilience/DatabaseResiliencePipeline.cs` | DB resilience pipeline |
| `SharedKernel.Tests/Integration/IntegrationTestBase.cs` | Testcontainers base class |
| `SharedKernel.Tests/Integration/PostgresContainerFixture.cs` | Postgres fixture |
| `SharedKernel.Tests/Integration/MongoContainerFixture.cs` | Mongo fixture |
| `SharedKernel.Tests/Integration/RabbitMqContainerFixture.cs` | RabbitMQ fixture |
| `ApplicationService.Tests/Integration/MongoEventStoreTests.cs` | Event store integration tests |
| `ApplicationService.Tests/Integration/ApplicationRepositoryTests.cs` | Repository integration tests |
| `IdentityService.Tests/Integration/UserRepositoryTests.cs` | User repository integration tests |
| `EvaluationService.Tests/Application/EvaluateApplicationHandlerTests.cs` | Unit tests |
| `NotificationService.Tests/Application/NotificationConsumerTests.cs` | Unit tests |
| `ApplicationService.Tests/Application/EvaluationCompletedConsumerTests.cs` | Unit tests |
| `ApplicationService.Tests/Application/DisbursementResultConsumerTests.cs` | Unit tests |
| `ApplicationService.Application/Consumers/EvaluationCompletedFaultConsumer.cs` | Fault consumer |
| `secrets/mongo_password.txt` | Dev secret (gitignored) |
| `secrets/redis_password.txt` | Dev secret (gitignored) |
| `secrets/rabbitmq_password.txt` | Dev secret (gitignored) |

### Modified files
| Path | Change |
|------|--------|
| `docker-compose.yml` | Add secrets, fix 5 password env vars, align health check intervals |
| `.env.example` | Add new secret placeholder keys |
| `MongoEventStore.cs` | Replace static dict with assembly scanning |
| `IdentityService/Api/Program.cs` | Add MassTransit retry policy |
| `StartupRegistryService/Api/Program.cs` | Add MassTransit retry policy |
| `IncentiveProgramService/Api/Program.cs` | Add MassTransit retry policy |
| `ApplicationService/Api/Program.cs` | Add MassTransit retry policy + pass domain assembly to MongoEventStore DI |
| `EvaluationService/Api/Program.cs` | Add MassTransit retry policy |
| `DisbursementService/Api/Program.cs` | Add MassTransit retry policy |
| `NotificationService/Api/Program.cs` | Add MassTransit retry policy |
| `SharedKernel/SharedKernel.csproj` | Add resilience package |
| `SharedKernel.Tests/SharedKernel.Tests.csproj` | Add Testcontainers packages |
| `ApplicationService.Tests/ApplicationService.Tests.csproj` | Add Testcontainers.MongoDb + Testcontainers.PostgreSql + coverlet |
| `IdentityService.Tests/IdentityService.Tests.csproj` | Add Testcontainers.PostgreSql + coverlet |

---

## Out of Scope

- API versioning (`/api/v1/`)
- Rate limiting middleware
- README and developer docs
- Soft-delete pattern
- Azure Key Vault live integration (covered by Variable Group design)
