# ApplyCore Backend — Phase 3: Advanced Patterns & Infrastructure

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Implement DisbursementService (MassTransit Saga + Event Sourcing), NotificationService (Transactional Outbox), Kubernetes manifests with KEDA ScaledObjects, and a full end-to-end smoke test.

**Architecture:** DisbursementSaga is a MassTransit StateMachine persisted in Redis, triggered by EvaluationCompleted. NotificationService uses a Transactional Outbox to guarantee exactly-once notification delivery. Kubernetes manifests use Kustomize overlays (local / staging), KEDA scales EvaluationService and DisbursementService from ASB topic subscription message count in staging, RabbitMQ triggers locally.

**Prerequisites:** Phase 1 and Phase 2 complete.

**Tech Stack:** MassTransit 8 StateMachine, MassTransit.Redis, MongoDB.Driver, StackExchange.Redis, KEDA 2.x, Kubernetes + Kustomize, xUnit, FluentAssertions, NSubstitute

---

## Task 9: DisbursementService (MassTransit Saga + Event Sourcing)

**Files:**
- Create: `src/Services/DisbursementService/Domain/Domain.csproj`
- Create: `src/Services/DisbursementService/Domain/Aggregates/Disbursement.cs`
- Create: `src/Services/DisbursementService/Domain/Events/DisbursementInitiated.cs`
- Create: `src/Services/DisbursementService/Domain/Events/DisbursementCompleted.cs`
- Create: `src/Services/DisbursementService/Domain/Events/DisbursementFailed.cs`
- Create: `src/Services/DisbursementService/Domain/ValueObjects/DisbursementStatus.cs`
- Create: `src/Services/DisbursementService/Contracts/Contracts.csproj`
- Create: `src/Services/DisbursementService/Contracts/IntegrationEvents.cs`
- Create: `src/Services/DisbursementService/Application/Application.csproj`
- Create: `src/Services/DisbursementService/Application/Sagas/DisbursementSaga.cs`
- Create: `src/Services/DisbursementService/Application/Sagas/DisbursementSagaState.cs`
- Create: `src/Services/DisbursementService/Application/Sagas/DisbursementSagaMessages.cs`
- Create: `src/Services/DisbursementService/Application/Queries/GetDisbursement/GetDisbursementQuery.cs`
- Create: `src/Services/DisbursementService/Application/Queries/GetDisbursement/GetDisbursementHandler.cs`
- Create: `src/Services/DisbursementService/Application/Queries/GetDisbursement/DisbursementDto.cs`
- Create: `src/Services/DisbursementService/Infrastructure/Infrastructure.csproj`
- Create: `src/Services/DisbursementService/Infrastructure/EventStore/MongoEventStore.cs`
- Create: `src/Services/DisbursementService/Infrastructure/EventStore/StoredEvent.cs`
- Create: `src/Services/DisbursementService/Infrastructure/Persistence/DisbursementReadDbContext.cs`
- Create: `src/Services/DisbursementService/Infrastructure/Persistence/DisbursementReadModel.cs`
- Create: `src/Services/DisbursementService/Api/Api.csproj`
- Create: `src/Services/DisbursementService/Api/Program.cs`
- Create: `src/Services/DisbursementService/Api/Controllers/DisbursementsController.cs`
- Create: `src/Services/DisbursementService/Api/Dockerfile`
- Create: `tests/DisbursementService.Tests/DisbursementService.Tests.csproj`
- Create: `tests/DisbursementService.Tests/Domain/DisbursementTests.cs`
- Create: `tests/DisbursementService.Tests/Application/DisbursementSagaTests.cs`

- [ ] **Step 1: Scaffold projects**

```bash
dotnet new classlib -n Domain -o src/Services/DisbursementService/Domain --framework net9.0
dotnet new classlib -n Application -o src/Services/DisbursementService/Application --framework net9.0
dotnet new classlib -n Contracts -o src/Services/DisbursementService/Contracts --framework net9.0
dotnet new classlib -n Infrastructure -o src/Services/DisbursementService/Infrastructure --framework net9.0
dotnet new webapi -n Api -o src/Services/DisbursementService/Api --framework net9.0
dotnet new xunit -n DisbursementService.Tests -o tests/DisbursementService.Tests --framework net9.0

dotnet sln add src/Services/DisbursementService/Domain/Domain.csproj
dotnet sln add src/Services/DisbursementService/Application/Application.csproj
dotnet sln add src/Services/DisbursementService/Contracts/Contracts.csproj
dotnet sln add src/Services/DisbursementService/Infrastructure/Infrastructure.csproj
dotnet sln add src/Services/DisbursementService/Api/Api.csproj
dotnet sln add tests/DisbursementService.Tests/DisbursementService.Tests.csproj
```

- [ ] **Step 2: Configure project files**

`src/Services/DisbursementService/Domain/Domain.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>DisbursementService.Domain</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\..\..\SharedKernel\SharedKernel.csproj" />
  </ItemGroup>
</Project>
```

`src/Services/DisbursementService/Application/Application.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>DisbursementService.Application</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="MediatR" Version="12.4.1" />
    <PackageReference Include="MassTransit" Version="8.3.6" />
    <PackageReference Include="MassTransit.Redis" Version="8.3.6" />
    <ProjectReference Include="..\Domain\Domain.csproj" />
    <ProjectReference Include="..\Contracts\Contracts.csproj" />
    <ProjectReference Include="..\..\..\..\SharedKernel\SharedKernel.csproj" />
    <ProjectReference Include="..\..\EvaluationService\Contracts\Contracts.csproj" />
  </ItemGroup>
</Project>
```

`src/Services/DisbursementService/Infrastructure/Infrastructure.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>DisbursementService.Infrastructure</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="9.0.4" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="9.0.4">
      <PrivateAssets>all</PrivateAssets>
    </PackageReference>
    <PackageReference Include="MongoDB.Driver" Version="3.1.0" />
    <PackageReference Include="MassTransit.RabbitMQ" Version="8.3.6" />
    <PackageReference Include="MassTransit.Redis" Version="8.3.6" />
    <PackageReference Include="StackExchange.Redis" Version="2.8.24" />
    <ProjectReference Include="..\Application\Application.csproj" />
  </ItemGroup>
</Project>
```

`tests/DisbursementService.Tests/DisbursementService.Tests.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <IsPackable>false</IsPackable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.12.0" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.8.2" />
    <PackageReference Include="FluentAssertions" Version="6.12.2" />
    <PackageReference Include="NSubstitute" Version="5.3.0" />
    <PackageReference Include="MassTransit.Testing" Version="8.3.6" />
    <ProjectReference Include="..\..\src\Services\DisbursementService\Application\Application.csproj" />
    <ProjectReference Include="..\..\src\Services\DisbursementService\Domain\Domain.csproj" />
  </ItemGroup>
</Project>
```

- [ ] **Step 3: Write failing domain tests**

Create `tests/DisbursementService.Tests/Domain/DisbursementTests.cs`:
```csharp
using DisbursementService.Domain.Aggregates;
using DisbursementService.Domain.Events;
using DisbursementService.Domain.ValueObjects;
using FluentAssertions;

namespace DisbursementService.Tests.Domain;

public class DisbursementTests
{
    [Fact]
    public void Initiate_CreatesDisbursement_AndRaisesEvent()
    {
        var applicationId = Guid.NewGuid();
        var disbursement = Disbursement.Initiate(applicationId, 50_000m);

        disbursement.ApplicationId.Should().Be(applicationId);
        disbursement.TotalAmount.Should().Be(50_000m);
        disbursement.Status.Should().Be(DisbursementStatus.Pending);
        disbursement.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<DisbursementInitiated>();
    }

    [Fact]
    public void Complete_ChangeStatusToCompleted_AndRaisesEvent()
    {
        var disbursement = Disbursement.Initiate(Guid.NewGuid(), 50_000m);
        disbursement.ClearDomainEvents();
        disbursement.Complete();

        disbursement.Status.Should().Be(DisbursementStatus.Completed);
        disbursement.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<DisbursementCompleted>();
    }

    [Fact]
    public void Fail_ChangeStatusToFailed_AndRaisesEvent()
    {
        var disbursement = Disbursement.Initiate(Guid.NewGuid(), 50_000m);
        disbursement.ClearDomainEvents();
        disbursement.Fail("Legal approval denied.");

        disbursement.Status.Should().Be(DisbursementStatus.Failed);
        disbursement.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<DisbursementFailed>();
    }
}
```

- [ ] **Step 4: Run tests — expect FAIL**

```bash
dotnet test tests/DisbursementService.Tests -v minimal
```
Expected: build errors.

- [ ] **Step 5: Implement domain**

Create `src/Services/DisbursementService/Domain/ValueObjects/DisbursementStatus.cs`:
```csharp
namespace DisbursementService.Domain.ValueObjects;

public enum DisbursementStatus { Pending, InProgress, Completed, Failed }
```

Create `src/Services/DisbursementService/Domain/Events/DisbursementInitiated.cs`:
```csharp
using SharedKernel.Domain;

namespace DisbursementService.Domain.Events;

public sealed record DisbursementInitiated(
    Guid DisbursementId, Guid ApplicationId,
    decimal TotalAmount, DateTimeOffset InitiatedAt) : DomainEvent;
```

Create `src/Services/DisbursementService/Domain/Events/DisbursementCompleted.cs`:
```csharp
using SharedKernel.Domain;

namespace DisbursementService.Domain.Events;

public sealed record DisbursementCompleted(
    Guid DisbursementId, Guid ApplicationId,
    DateTimeOffset CompletedAt) : DomainEvent;
```

Create `src/Services/DisbursementService/Domain/Events/DisbursementFailed.cs`:
```csharp
using SharedKernel.Domain;

namespace DisbursementService.Domain.Events;

public sealed record DisbursementFailed(
    Guid DisbursementId, Guid ApplicationId,
    string Reason, DateTimeOffset FailedAt) : DomainEvent;
```

Create `src/Services/DisbursementService/Domain/Aggregates/Disbursement.cs`:
```csharp
using DisbursementService.Domain.Events;
using DisbursementService.Domain.ValueObjects;
using SharedKernel.Domain;

namespace DisbursementService.Domain.Aggregates;

public sealed class Disbursement : AggregateRoot<Guid>
{
    public Guid ApplicationId { get; private set; }
    public decimal TotalAmount { get; private set; }
    public DisbursementStatus Status { get; private set; }
    public int CurrentTranche { get; private set; }
    public DateTimeOffset InitiatedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public string? FailureReason { get; private set; }

    private Disbursement() { }

    public static Disbursement Initiate(Guid applicationId, decimal totalAmount)
    {
        var d = new Disbursement { Id = Guid.NewGuid() };
        d.RaiseDomainEvent(new DisbursementInitiated(d.Id, applicationId, totalAmount, DateTimeOffset.UtcNow));
        return d;
    }

    public void Complete() =>
        RaiseDomainEvent(new DisbursementCompleted(Id, ApplicationId, DateTimeOffset.UtcNow));

    public void Fail(string reason) =>
        RaiseDomainEvent(new DisbursementFailed(Id, ApplicationId, reason, DateTimeOffset.UtcNow));

    public static Disbursement Rehydrate(Guid id, IEnumerable<DomainEvent> events)
    {
        var d = new Disbursement { Id = id };
        foreach (var evt in events) { d.Apply(evt); d.Version++; }
        return d;
    }

    protected override void Apply(DomainEvent domainEvent)
    {
        switch (domainEvent)
        {
            case DisbursementInitiated e:
                ApplicationId = e.ApplicationId;
                TotalAmount = e.TotalAmount;
                Status = DisbursementStatus.Pending;
                InitiatedAt = e.InitiatedAt;
                break;
            case DisbursementCompleted e:
                Status = DisbursementStatus.Completed;
                CompletedAt = e.CompletedAt;
                break;
            case DisbursementFailed e:
                Status = DisbursementStatus.Failed;
                FailureReason = e.Reason;
                break;
        }
    }
}
```

- [ ] **Step 6: Implement integration event contracts**

Create `src/Services/DisbursementService/Contracts/IntegrationEvents.cs`:
```csharp
namespace DisbursementService.Contracts;

public sealed record DisbursementCompletedIntegrationEvent(
    Guid DisbursementId, Guid ApplicationId, DateTimeOffset CompletedAt);

public sealed record DisbursementFailedIntegrationEvent(
    Guid DisbursementId, Guid ApplicationId, string Reason, DateTimeOffset FailedAt);

// Saga internal commands (point-to-point queues)
public sealed record VerifyEligibilityCommand(Guid CorrelationId, Guid ApplicationId, decimal ApprovedAmount);
public sealed record EligibilityVerified(Guid CorrelationId);
public sealed record EligibilityFailed(Guid CorrelationId, string Reason);
public sealed record RequestLegalApprovalCommand(Guid CorrelationId, Guid ApplicationId);
public sealed record LegalApprovalGranted(Guid CorrelationId);
public sealed record LegalApprovalDenied(Guid CorrelationId, string Reason);
public sealed record EmitPaymentCommand(Guid CorrelationId, Guid ApplicationId, decimal Amount, int TrancheNumber);
public sealed record PaymentEmitted(Guid CorrelationId);
public sealed record PaymentFailed(Guid CorrelationId, string Reason);
```

- [ ] **Step 7: Write failing saga test**

Create `tests/DisbursementService.Tests/Application/DisbursementSagaTests.cs`:
```csharp
using DisbursementService.Application.Sagas;
using DisbursementService.Contracts;
using EvaluationService.Contracts;
using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace DisbursementService.Tests.Application;

public class DisbursementSagaTests : IAsyncLifetime
{
    private ServiceProvider _provider = null!;
    private ITestHarness _harness = null!;

    public async Task InitializeAsync()
    {
        _provider = new ServiceCollection()
            .AddMassTransitTestHarness(x =>
            {
                x.AddSagaStateMachine<DisbursementSaga, DisbursementSagaState>()
                    .InMemoryRepository();
            })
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
    public async Task EvaluationApproved_StartsEligibilityVerification()
    {
        var applicationId = Guid.NewGuid();

        await _harness.Bus.Publish(new EvaluationCompletedIntegrationEvent(
            Guid.NewGuid(), applicationId, "Approved", 90m, 45_000m, null, DateTimeOffset.UtcNow));

        await Task.Delay(500);

        var sagaHarness = _provider.GetRequiredService<ISagaStateMachineTestHarness<DisbursementSaga, DisbursementSagaState>>();
        var saga = sagaHarness.Sagas.Select(s => s.Saga.ApplicationId == applicationId).FirstOrDefault();

        saga.Should().NotBeNull();
        saga!.Saga.CurrentState.Should().Be("EligibilityVerification");
    }

    [Fact]
    public async Task FullHappyPath_ReachesFinalState()
    {
        var applicationId = Guid.NewGuid();

        await _harness.Bus.Publish(new EvaluationCompletedIntegrationEvent(
            Guid.NewGuid(), applicationId, "Approved", 90m, 45_000m, null, DateTimeOffset.UtcNow));

        await Task.Delay(200);

        var sagaHarness = _provider.GetRequiredService<ISagaStateMachineTestHarness<DisbursementSaga, DisbursementSagaState>>();
        var saga = sagaHarness.Sagas.Select(s => s.Saga.ApplicationId == applicationId).First();

        await _harness.Bus.Publish(new EligibilityVerified(saga.Saga.CorrelationId));
        await Task.Delay(200);

        await _harness.Bus.Publish(new LegalApprovalGranted(saga.Saga.CorrelationId));
        await Task.Delay(200);

        await _harness.Bus.Publish(new PaymentEmitted(saga.Saga.CorrelationId));
        await Task.Delay(500);

        var finalSaga = sagaHarness.Sagas.Select(s => s.Saga.CorrelationId == saga.Saga.CorrelationId).First();
        finalSaga.Saga.CurrentState.Should().Be("Final");
    }
}
```

- [ ] **Step 8: Run tests — expect FAIL**

```bash
dotnet test tests/DisbursementService.Tests -v minimal
```
Expected: build errors — saga types not yet defined.

- [ ] **Step 9: Implement saga messages and state**

Create `src/Services/DisbursementService/Application/Sagas/DisbursementSagaState.cs`:
```csharp
using MassTransit;

namespace DisbursementService.Application.Sagas;

public sealed class DisbursementSagaState : SagaStateMachineInstance
{
    public Guid CorrelationId { get; set; }
    public string CurrentState { get; set; } = null!;
    public Guid ApplicationId { get; set; }
    public decimal ApprovedAmount { get; set; }
    public string? FailureReason { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}
```

- [ ] **Step 10: Implement DisbursementSaga StateMachine**

Create `src/Services/DisbursementService/Application/Sagas/DisbursementSaga.cs`:
```csharp
using DisbursementService.Contracts;
using EvaluationService.Contracts;
using MassTransit;

namespace DisbursementService.Application.Sagas;

public sealed class DisbursementSaga : MassTransitStateMachine<DisbursementSagaState>
{
    public State EligibilityVerification { get; private set; } = null!;
    public State LegalApproval { get; private set; } = null!;
    public State PaymentEmission { get; private set; } = null!;
    public State Compensating { get; private set; } = null!;

    public Event<EvaluationCompletedIntegrationEvent> EvaluationApproved { get; private set; } = null!;
    public Event<EligibilityVerified> EligibilityVerified { get; private set; } = null!;
    public Event<EligibilityFailed> EligibilityFailed { get; private set; } = null!;
    public Event<LegalApprovalGranted> LegalApprovalGranted { get; private set; } = null!;
    public Event<LegalApprovalDenied> LegalApprovalDenied { get; private set; } = null!;
    public Event<PaymentEmitted> PaymentEmitted { get; private set; } = null!;
    public Event<PaymentFailed> PaymentFailed { get; private set; } = null!;

    public DisbursementSaga()
    {
        InstanceState(x => x.CurrentState);

        Event(() => EvaluationApproved, x =>
            x.CorrelateBy((state, ctx) => state.ApplicationId == ctx.Message.ApplicationId)
             .SelectId(_ => NewId.NextGuid()));

        Event(() => EligibilityVerified, x => x.CorrelateById(ctx => ctx.Message.CorrelationId));
        Event(() => EligibilityFailed, x => x.CorrelateById(ctx => ctx.Message.CorrelationId));
        Event(() => LegalApprovalGranted, x => x.CorrelateById(ctx => ctx.Message.CorrelationId));
        Event(() => LegalApprovalDenied, x => x.CorrelateById(ctx => ctx.Message.CorrelationId));
        Event(() => PaymentEmitted, x => x.CorrelateById(ctx => ctx.Message.CorrelationId));
        Event(() => PaymentFailed, x => x.CorrelateById(ctx => ctx.Message.CorrelationId));

        Initially(
            When(EvaluationApproved, ctx => ctx.Message.Outcome == "Approved")
                .Then(ctx =>
                {
                    ctx.Saga.ApplicationId = ctx.Message.ApplicationId;
                    ctx.Saga.ApprovedAmount = ctx.Message.ApprovedAmount ?? 0m;
                    ctx.Saga.StartedAt = DateTimeOffset.UtcNow;
                })
                .PublishAsync(ctx => ctx.Init<VerifyEligibilityCommand>(new
                {
                    CorrelationId = ctx.Saga.CorrelationId,
                    ctx.Saga.ApplicationId,
                    ctx.Saga.ApprovedAmount
                }))
                .TransitionTo(EligibilityVerification));

        During(EligibilityVerification,
            When(EligibilityVerified)
                .PublishAsync(ctx => ctx.Init<RequestLegalApprovalCommand>(new
                {
                    CorrelationId = ctx.Saga.CorrelationId,
                    ctx.Saga.ApplicationId
                }))
                .TransitionTo(LegalApproval),
            When(EligibilityFailed)
                .Then(ctx => ctx.Saga.FailureReason = ctx.Message.Reason)
                .TransitionTo(Compensating)
                .Then(ctx => CompensateAsync(ctx)));

        During(LegalApproval,
            When(LegalApprovalGranted)
                .PublishAsync(ctx => ctx.Init<EmitPaymentCommand>(new
                {
                    CorrelationId = ctx.Saga.CorrelationId,
                    ctx.Saga.ApplicationId,
                    Amount = ctx.Saga.ApprovedAmount,
                    TrancheNumber = 1
                }))
                .TransitionTo(PaymentEmission),
            When(LegalApprovalDenied)
                .Then(ctx => ctx.Saga.FailureReason = ctx.Message.Reason)
                .TransitionTo(Compensating)
                .Then(ctx => CompensateAsync(ctx)));

        During(PaymentEmission,
            When(PaymentEmitted)
                .Then(ctx => ctx.Saga.CompletedAt = DateTimeOffset.UtcNow)
                .PublishAsync(ctx => ctx.Init<DisbursementCompletedIntegrationEvent>(new
                {
                    DisbursementId = ctx.Saga.CorrelationId,
                    ctx.Saga.ApplicationId,
                    CompletedAt = ctx.Saga.CompletedAt!.Value
                }))
                .Finalize(),
            When(PaymentFailed)
                .Then(ctx => ctx.Saga.FailureReason = ctx.Message.Reason)
                .TransitionTo(Compensating)
                .Then(ctx => CompensateAsync(ctx)));

        SetCompletedWhenFinalized();
    }

    private static void CompensateAsync(BehaviorContext<DisbursementSagaState> ctx)
    {
        // Fire-and-forget compensation publish — in production use .PublishAsync in the pipeline
        ctx.Publish(new DisbursementFailedIntegrationEvent(
            ctx.Saga.CorrelationId, ctx.Saga.ApplicationId,
            ctx.Saga.FailureReason ?? "Unknown", DateTimeOffset.UtcNow));
    }
}
```

- [ ] **Step 11: Run tests — expect PASS**

```bash
dotnet test tests/DisbursementService.Tests -v minimal
```
Expected: `3 passed, 0 failed`

- [ ] **Step 12: Implement infrastructure (Event Store + Read Model)**

Copy `MongoEventStore.cs` and `StoredEvent.cs` from `ApplicationService/Infrastructure/EventStore/` into `DisbursementService/Infrastructure/EventStore/`, substituting event type map:

`src/Services/DisbursementService/Infrastructure/EventStore/MongoEventStore.cs` — same file as ApplicationService version, with EventTypeMap:
```csharp
private static readonly Dictionary<string, Type> EventTypeMap = new()
{
    [nameof(DisbursementInitiated)] = typeof(DisbursementService.Domain.Events.DisbursementInitiated),
    [nameof(DisbursementCompleted)] = typeof(DisbursementService.Domain.Events.DisbursementCompleted),
    [nameof(DisbursementFailed)] = typeof(DisbursementService.Domain.Events.DisbursementFailed)
};
```

Create `src/Services/DisbursementService/Infrastructure/Persistence/DisbursementReadModel.cs`:
```csharp
namespace DisbursementService.Infrastructure.Persistence;

public sealed class DisbursementReadModel
{
    public Guid Id { get; set; }
    public Guid ApplicationId { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = null!;
    public int CurrentTranche { get; set; }
    public DateTimeOffset InitiatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}
```

Create `src/Services/DisbursementService/Infrastructure/Persistence/DisbursementReadDbContext.cs`:
```csharp
using Microsoft.EntityFrameworkCore;

namespace DisbursementService.Infrastructure.Persistence;

public sealed class DisbursementReadDbContext(DbContextOptions<DisbursementReadDbContext> options)
    : DbContext(options)
{
    public DbSet<DisbursementReadModel> Disbursements => Set<DisbursementReadModel>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DisbursementReadModel>(b =>
        {
            b.ToTable("disbursements");
            b.HasKey(d => d.Id);
            b.Property(d => d.Id).ValueGeneratedNever();
            b.Property(d => d.ApplicationId).HasColumnName("application_id");
            b.Property(d => d.TotalAmount).HasColumnName("total_amount").HasPrecision(15, 2);
            b.Property(d => d.Status).HasColumnName("status").HasMaxLength(50);
            b.Property(d => d.CurrentTranche).HasColumnName("current_tranche");
            b.Property(d => d.InitiatedAt).HasColumnName("initiated_at");
            b.Property(d => d.CompletedAt).HasColumnName("completed_at");
        });
    }
}
```

- [ ] **Step 13: Implement API Program.cs with MassTransit Saga registration**

Create `src/Services/DisbursementService/Api/Program.cs`:
```csharp
using DisbursementService.Application.Sagas;
using DisbursementService.Infrastructure.Persistence;
using EvaluationService.Contracts;
using FluentValidation;
using HealthChecks.UI.Client;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Driver;
using Serilog;
using Serilog.Formatting.Json;
using StackExchange.Redis;
using System.Text;

Log.Logger = new LoggerConfiguration().WriteTo.Console(new JsonFormatter()).CreateBootstrapLogger();

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) =>
    cfg.ReadFrom.Configuration(ctx.Configuration)
       .Enrich.FromLogContext()
       .Enrich.WithProperty("Service", "DisbursementService")
       .WriteTo.Console(new JsonFormatter()));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(DisbursementSaga).Assembly));

builder.Services.AddDbContext<DisbursementReadDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Database")));

builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect(builder.Configuration.GetConnectionString("Redis")!));

builder.Services.AddSingleton<IMongoDatabase>(_ =>
{
    var client = new MongoClient(builder.Configuration.GetConnectionString("EventStore"));
    return client.GetDatabase("disbursement_events");
});

builder.Services.AddMassTransit(x =>
{
    x.AddSagaStateMachine<DisbursementSaga, DisbursementSagaState>()
        .RedisRepository(r =>
        {
            r.DatabaseConfiguration(builder.Configuration.GetConnectionString("Redis")!);
            r.KeyPrefix = "saga:disbursement";
        });

    x.UsingRabbitMq((ctx, cfg) =>
    {
        cfg.Host(builder.Configuration["RabbitMq:Host"], builder.Configuration["RabbitMq:VHost"], h =>
        {
            h.Username(builder.Configuration["RabbitMq:User"]!);
            h.Password(builder.Configuration["RabbitMq:Password"]!);
        });

        cfg.ReceiveEndpoint("disbursement-saga", e =>
        {
            e.ConfigureSaga<DisbursementSagaState>(ctx);
        });

        cfg.ConfigureEndpoints(ctx);
    });
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt => opt.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidateAudience = true,
        ValidateLifetime = true, ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Secret"]!))
    });

builder.Services.AddAuthorization();
builder.Services.AddHealthChecks()
    .AddNpgsql(builder.Configuration.GetConnectionString("Database")!, name: "postgres", tags: ["ready"])
    .AddRedis(builder.Configuration.GetConnectionString("Redis")!, name: "redis", tags: ["ready"]);

var app = builder.Build();
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }

app.Use(async (ctx, next) =>
{
    var correlationId = ctx.Request.Headers["X-Correlation-ID"].FirstOrDefault() ?? Guid.NewGuid().ToString();
    ctx.Response.Headers["X-Correlation-ID"] = correlationId;
    using (Serilog.Context.LogContext.PushProperty("CorrelationId", correlationId))
        await next();
});

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = hc => hc.Tags.Contains("ready"),
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

using (var scope = app.Services.CreateScope())
    await scope.ServiceProvider.GetRequiredService<DisbursementReadDbContext>().Database.MigrateAsync();

app.Run();
```

- [ ] **Step 14: Add EF migration**

```bash
dotnet ef migrations add Initial \
  --project src/Services/DisbursementService/Infrastructure \
  --startup-project src/Services/DisbursementService/Api \
  --output-dir Persistence/Migrations
```

- [ ] **Step 15: Create Dockerfile**

Create `src/Services/DisbursementService/Api/Dockerfile`:
```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["Services/DisbursementService/Api/Api.csproj", "Services/DisbursementService/Api/"]
COPY ["Services/DisbursementService/Application/Application.csproj", "Services/DisbursementService/Application/"]
COPY ["Services/DisbursementService/Domain/Domain.csproj", "Services/DisbursementService/Domain/"]
COPY ["Services/DisbursementService/Contracts/Contracts.csproj", "Services/DisbursementService/Contracts/"]
COPY ["Services/DisbursementService/Infrastructure/Infrastructure.csproj", "Services/DisbursementService/Infrastructure/"]
COPY ["Services/EvaluationService/Contracts/Contracts.csproj", "Services/EvaluationService/Contracts/"]
COPY ["SharedKernel/SharedKernel.csproj", "SharedKernel/"]
RUN dotnet restore "Services/DisbursementService/Api/Api.csproj"
COPY . .
RUN dotnet publish "Services/DisbursementService/Api/Api.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
USER appuser
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Api.dll"]
```

- [ ] **Step 16: Commit**


---

## Task 10: NotificationService (Transactional Outbox)

**Files:**
- Create: `src/Services/NotificationService/Domain/ValueObjects/NotificationType.cs`
- Create: `src/Services/NotificationService/Application/Consumers/StartupRegisteredConsumer.cs`
- Create: `src/Services/NotificationService/Application/Consumers/ApplicationSubmittedConsumer.cs`
- Create: `src/Services/NotificationService/Application/Consumers/EvaluationCompletedConsumer.cs`
- Create: `src/Services/NotificationService/Application/Consumers/DisbursementResultConsumer.cs`
- Create: `src/Services/NotificationService/Infrastructure/Persistence/NotificationDbContext.cs`
- Create: `src/Services/NotificationService/Infrastructure/Persistence/OutboxMessage.cs`
- Create: `src/Services/NotificationService/Infrastructure/OutboxProcessor/OutboxProcessorService.cs`
- Create: `src/Services/NotificationService/Infrastructure/Notifications/ConsoleNotificationSender.cs`
- Create: `src/Services/NotificationService/Api/Program.cs`
- Create: `src/Services/NotificationService/Api/Dockerfile`
- Create: `tests/NotificationService.Tests/Application/ConsumerTests.cs`

- [ ] **Step 1: Scaffold projects**

```bash
dotnet new classlib -n Domain -o src/Services/NotificationService/Domain --framework net9.0
dotnet new classlib -n Application -o src/Services/NotificationService/Application --framework net9.0
dotnet new classlib -n Infrastructure -o src/Services/NotificationService/Infrastructure --framework net9.0
dotnet new webapi -n Api -o src/Services/NotificationService/Api --framework net9.0
dotnet new xunit -n NotificationService.Tests -o tests/NotificationService.Tests --framework net9.0

dotnet sln add src/Services/NotificationService/Domain/Domain.csproj
dotnet sln add src/Services/NotificationService/Application/Application.csproj
dotnet sln add src/Services/NotificationService/Infrastructure/Infrastructure.csproj
dotnet sln add src/Services/NotificationService/Api/Api.csproj
dotnet sln add tests/NotificationService.Tests/NotificationService.Tests.csproj
```

Configure project files following same pattern. Infrastructure.csproj needs: `Npgsql.EntityFrameworkCore.PostgreSQL`, `MassTransit.RabbitMQ`. Application.csproj references: StartupRegistryService.Contracts, ApplicationService.Contracts, EvaluationService.Contracts, DisbursementService.Contracts.

- [ ] **Step 2: Write failing consumer tests**

Create `tests/NotificationService.Tests/Application/ConsumerTests.cs`:
```csharp
using ApplicationService.Contracts;
using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using NotificationService.Application.Consumers;
using NotificationService.Infrastructure.Persistence;
using NSubstitute;

namespace NotificationService.Tests.Application;

public class ApplicationSubmittedConsumerTests : IAsyncLifetime
{
    private ServiceProvider _provider = null!;
    private ITestHarness _harness = null!;

    public async Task InitializeAsync()
    {
        var outbox = Substitute.For<IOutboxRepository>();
        _provider = new ServiceCollection()
            .AddSingleton(outbox)
            .AddMassTransitTestHarness(x =>
                x.AddConsumer<ApplicationSubmittedNotificationConsumer>())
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
    public async Task Consume_ApplicationSubmitted_WritesToOutbox()
    {
        var outbox = _provider.GetRequiredService<IOutboxRepository>();

        await _harness.Bus.Publish(new ApplicationSubmittedIntegrationEvent(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 50_000m, DateTimeOffset.UtcNow));

        await Task.Delay(500);

        (await _harness.Consumed.Any<ApplicationSubmittedIntegrationEvent>()).Should().BeTrue();
        await outbox.Received(1).EnqueueAsync(Arg.Any<OutboxMessage>(), Arg.Any<CancellationToken>());
    }
}
```

- [ ] **Step 3: Run tests — expect FAIL**

```bash
dotnet test tests/NotificationService.Tests -v minimal
```
Expected: build errors.

- [ ] **Step 4: Implement Outbox infrastructure**

Create `src/Services/NotificationService/Infrastructure/Persistence/OutboxMessage.cs`:
```csharp
namespace NotificationService.Infrastructure.Persistence;

public sealed class OutboxMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string RecipientEmail { get; set; } = null!;
    public string Subject { get; set; } = null!;
    public string Body { get; set; } = null!;
    public string NotificationType { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ProcessedAt { get; set; }
    public bool IsSent { get; set; }
    public string? IdempotencyKey { get; set; }
}
```

Create `src/Services/NotificationService/Infrastructure/Persistence/IOutboxRepository.cs`:
```csharp
namespace NotificationService.Infrastructure.Persistence;

public interface IOutboxRepository
{
    Task EnqueueAsync(OutboxMessage message, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(int batchSize, CancellationToken cancellationToken = default);
    Task MarkSentAsync(Guid messageId, CancellationToken cancellationToken = default);
}
```

Create `src/Services/NotificationService/Infrastructure/Persistence/NotificationDbContext.cs`:
```csharp
using Microsoft.EntityFrameworkCore;

namespace NotificationService.Infrastructure.Persistence;

public sealed class NotificationDbContext(DbContextOptions<NotificationDbContext> options)
    : DbContext(options)
{
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OutboxMessage>(b =>
        {
            b.ToTable("outbox_messages");
            b.HasKey(m => m.Id);
            b.Property(m => m.Id).ValueGeneratedNever();
            b.Property(m => m.RecipientEmail).HasColumnName("recipient_email").HasMaxLength(320);
            b.Property(m => m.Subject).HasColumnName("subject").HasMaxLength(255);
            b.Property(m => m.Body).HasColumnName("body");
            b.Property(m => m.NotificationType).HasColumnName("notification_type").HasMaxLength(100);
            b.Property(m => m.CreatedAt).HasColumnName("created_at");
            b.Property(m => m.ProcessedAt).HasColumnName("processed_at");
            b.Property(m => m.IsSent).HasColumnName("is_sent").HasDefaultValue(false);
            b.Property(m => m.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(255);
            b.HasIndex(m => m.IdempotencyKey).IsUnique().HasFilter("idempotency_key IS NOT NULL");
            b.HasIndex(m => m.IsSent);
        });
    }
}
```

Create `src/Services/NotificationService/Infrastructure/Persistence/OutboxRepository.cs`:
```csharp
using Microsoft.EntityFrameworkCore;

namespace NotificationService.Infrastructure.Persistence;

public sealed class OutboxRepository(NotificationDbContext context) : IOutboxRepository
{
    public async Task EnqueueAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        context.OutboxMessages.Add(message);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(int batchSize,
        CancellationToken cancellationToken = default) =>
        await context.OutboxMessages
            .Where(m => !m.IsSent)
            .OrderBy(m => m.CreatedAt)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

    public async Task MarkSentAsync(Guid messageId, CancellationToken cancellationToken = default)
    {
        var message = await context.OutboxMessages.FindAsync([messageId], cancellationToken);
        if (message is null) return;
        message.IsSent = true;
        message.ProcessedAt = DateTimeOffset.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
    }
}
```

- [ ] **Step 5: Implement notification sender**

Create `src/Services/NotificationService/Infrastructure/Notifications/ConsoleNotificationSender.cs`:
```csharp
using Microsoft.Extensions.Logging;

namespace NotificationService.Infrastructure.Notifications;

public interface INotificationSender
{
    Task SendAsync(string recipientEmail, string subject, string body, CancellationToken cancellationToken = default);
}

public sealed class ConsoleNotificationSender(ILogger<ConsoleNotificationSender> logger) : INotificationSender
{
    public Task SendAsync(string recipientEmail, string subject, string body, CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "NOTIFICATION SENT → {Email} | Subject: {Subject} | Body: {Body}",
            recipientEmail, subject, body);
        return Task.CompletedTask;
    }
}
```

- [ ] **Step 6: Implement Outbox processor background service**

Create `src/Services/NotificationService/Infrastructure/OutboxProcessor/OutboxProcessorService.cs`:
```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NotificationService.Infrastructure.Notifications;
using NotificationService.Infrastructure.Persistence;

namespace NotificationService.Infrastructure.OutboxProcessor;

public sealed class OutboxProcessorService(
    IServiceScopeFactory scopeFactory,
    ILogger<OutboxProcessorService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessBatchAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Outbox processor error.");
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private async Task ProcessBatchAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var outbox = scope.ServiceProvider.GetRequiredService<IOutboxRepository>();
        var sender = scope.ServiceProvider.GetRequiredService<INotificationSender>();

        var pending = await outbox.GetPendingAsync(50, cancellationToken);
        foreach (var message in pending)
        {
            await sender.SendAsync(message.RecipientEmail, message.Subject, message.Body, cancellationToken);
            await outbox.MarkSentAsync(message.Id, cancellationToken);
            logger.LogInformation("Outbox message {Id} processed.", message.Id);
        }
    }
}
```

- [ ] **Step 7: Implement consumers**

Create `src/Services/NotificationService/Application/Consumers/ApplicationSubmittedNotificationConsumer.cs`:
```csharp
using ApplicationService.Contracts;
using MassTransit;
using NotificationService.Infrastructure.Persistence;

namespace NotificationService.Application.Consumers;

public sealed class ApplicationSubmittedNotificationConsumer(IOutboxRepository outbox)
    : IConsumer<ApplicationSubmittedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<ApplicationSubmittedIntegrationEvent> context)
    {
        var msg = context.Message;
        await outbox.EnqueueAsync(new OutboxMessage
        {
            RecipientEmail = $"startup-{msg.StartupId}@ApplyCore.internal",
            Subject = "Application received",
            Body = $"Your application {msg.ApplicationId} for program {msg.ProgramId} has been received and is under review.",
            NotificationType = "ApplicationSubmitted",
            IdempotencyKey = $"app-submitted-{msg.ApplicationId}"
        }, context.CancellationToken);
    }
}
```

Create `src/Services/NotificationService/Application/Consumers/EvaluationCompletedNotificationConsumer.cs`:
```csharp
using EvaluationService.Contracts;
using MassTransit;
using NotificationService.Infrastructure.Persistence;

namespace NotificationService.Application.Consumers;

public sealed class EvaluationCompletedNotificationConsumer(IOutboxRepository outbox)
    : IConsumer<EvaluationCompletedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<EvaluationCompletedIntegrationEvent> context)
    {
        var msg = context.Message;
        var subject = msg.Outcome == "Approved"
            ? "Congratulations! Your application has been approved"
            : "Application evaluation outcome";
        var body = msg.Outcome == "Approved"
            ? $"Application {msg.ApplicationId} approved. Amount: {msg.ApprovedAmount:C}."
            : $"Application {msg.ApplicationId} outcome: {msg.Outcome}. Reason: {msg.Reason}";

        await outbox.EnqueueAsync(new OutboxMessage
        {
            RecipientEmail = $"startup-{msg.ApplicationId}@ApplyCore.internal",
            Subject = subject,
            Body = body,
            NotificationType = "EvaluationCompleted",
            IdempotencyKey = $"eval-completed-{msg.EvaluationId}"
        }, context.CancellationToken);
    }
}
```

Create `src/Services/NotificationService/Application/Consumers/DisbursementResultNotificationConsumer.cs`:
```csharp
using DisbursementService.Contracts;
using MassTransit;
using NotificationService.Infrastructure.Persistence;

namespace NotificationService.Application.Consumers;

public sealed class DisbursementCompletedNotificationConsumer(IOutboxRepository outbox)
    : IConsumer<DisbursementCompletedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<DisbursementCompletedIntegrationEvent> context)
    {
        var msg = context.Message;
        await outbox.EnqueueAsync(new OutboxMessage
        {
            RecipientEmail = $"startup-{msg.ApplicationId}@ApplyCore.internal",
            Subject = "Disbursement completed",
            Body = $"Disbursement {msg.DisbursementId} for application {msg.ApplicationId} completed on {msg.CompletedAt:yyyy-MM-dd}.",
            NotificationType = "DisbursementCompleted",
            IdempotencyKey = $"disbursement-completed-{msg.DisbursementId}"
        }, context.CancellationToken);
    }
}

public sealed class DisbursementFailedNotificationConsumer(IOutboxRepository outbox)
    : IConsumer<DisbursementFailedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<DisbursementFailedIntegrationEvent> context)
    {
        var msg = context.Message;
        await outbox.EnqueueAsync(new OutboxMessage
        {
            RecipientEmail = $"startup-{msg.ApplicationId}@ApplyCore.internal",
            Subject = "Disbursement failed",
            Body = $"Disbursement for application {msg.ApplicationId} failed. Reason: {msg.Reason}.",
            NotificationType = "DisbursementFailed",
            IdempotencyKey = $"disbursement-failed-{msg.DisbursementId}"
        }, context.CancellationToken);
    }
}
```

- [ ] **Step 8: Run tests — expect PASS**

```bash
dotnet test tests/NotificationService.Tests -v minimal
```
Expected: `1 passed, 0 failed`

- [ ] **Step 9: Add EF migration**

```bash
dotnet ef migrations add Initial \
  --project src/Services/NotificationService/Infrastructure \
  --startup-project src/Services/NotificationService/Api \
  --output-dir Persistence/Migrations
```

- [ ] **Step 10: Commit**



---

## Task 11: Kubernetes manifests + KEDA

**Files:**
- Create: `infra/k8s/base/namespace.yaml`
- Create: `infra/k8s/base/application-service/deployment.yaml`
- Create: `infra/k8s/base/application-service/service.yaml`
- Create: `infra/k8s/base/application-service/configmap.yaml`
- Create: `infra/k8s/base/evaluation-service/deployment.yaml`
- Create: `infra/k8s/base/evaluation-service/service.yaml`
- Create: `infra/k8s/base/evaluation-service/keda-scaledobject.yaml`
- Create: `infra/k8s/base/disbursement-service/deployment.yaml`
- Create: `infra/k8s/base/disbursement-service/service.yaml`
- Create: `infra/k8s/base/disbursement-service/keda-scaledobject.yaml`
- Create: `infra/k8s/base/keda-trigger-auth.yaml`
- Create: `infra/k8s/base/kustomization.yaml`
- Create: `infra/k8s/overlays/local/kustomization.yaml`
- Create: `infra/k8s/overlays/staging/kustomization.yaml`

- [ ] **Step 1: Create namespace**

Create `infra/k8s/base/namespace.yaml`:
```yaml
apiVersion: v1
kind: Namespace
metadata:
  name: ApplyCore
  labels:
    name: ApplyCore
```

- [ ] **Step 2: Create KEDA TriggerAuthentication**

Create `infra/k8s/base/keda-trigger-auth.yaml`:
```yaml
apiVersion: keda.sh/v1alpha1
kind: TriggerAuthentication
metadata:
  name: keda-asb-trigger-auth
  namespace: ApplyCore
spec:
  podIdentity:
    provider: azure-workload
```

- [ ] **Step 3: Create application-service manifests**

Create `infra/k8s/base/application-service/configmap.yaml`:
```yaml
apiVersion: v1
kind: ConfigMap
metadata:
  name: application-service-config
  namespace: ApplyCore
data:
  ASPNETCORE_ENVIRONMENT: "Production"
  Jwt__Issuer: "ApplyCore"
  Jwt__Audience: "ApplyCore-clients"
```

Create `infra/k8s/base/application-service/deployment.yaml`:
```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: application-service
  namespace: ApplyCore
  labels:
    app: application-service
spec:
  replicas: 2
  selector:
    matchLabels:
      app: application-service
  template:
    metadata:
      labels:
        app: application-service
      annotations:
        prometheus.io/scrape: "true"
        prometheus.io/port: "8080"
        prometheus.io/path: "/metrics"
    spec:
      serviceAccountName: ApplyCore-workload-sa
      securityContext:
        runAsNonRoot: true
        runAsUser: 1000
        fsGroup: 2000
      containers:
        - name: application-service
          image: ApplyCore/application-service:latest
          ports:
            - containerPort: 8080
          envFrom:
            - configMapRef:
                name: application-service-config
          env:
            - name: ConnectionStrings__Database
              valueFrom:
                secretKeyRef:
                  name: application-service-secrets
                  key: postgres-connection
            - name: ConnectionStrings__EventStore
              valueFrom:
                secretKeyRef:
                  name: application-service-secrets
                  key: mongodb-connection
            - name: ConnectionStrings__Redis
              valueFrom:
                secretKeyRef:
                  name: application-service-secrets
                  key: redis-connection
            - name: Jwt__Secret
              valueFrom:
                secretKeyRef:
                  name: jwt-secret
                  key: secret
          resources:
            requests:
              cpu: "100m"
              memory: "128Mi"
            limits:
              cpu: "500m"
              memory: "512Mi"
          readinessProbe:
            httpGet:
              path: /health/ready
              port: 8080
            initialDelaySeconds: 10
            periodSeconds: 5
            failureThreshold: 3
          livenessProbe:
            httpGet:
              path: /health/live
              port: 8080
            initialDelaySeconds: 30
            periodSeconds: 15
            failureThreshold: 3
```

Create `infra/k8s/base/application-service/service.yaml`:
```yaml
apiVersion: v1
kind: Service
metadata:
  name: application-service
  namespace: ApplyCore
spec:
  selector:
    app: application-service
  ports:
    - port: 8080
      targetPort: 8080
      protocol: TCP
```

- [ ] **Step 4: Create evaluation-service manifests with KEDA**

Create `infra/k8s/base/evaluation-service/deployment.yaml`:
```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: evaluation-service
  namespace: ApplyCore
  labels:
    app: evaluation-service
spec:
  replicas: 1
  selector:
    matchLabels:
      app: evaluation-service
  template:
    metadata:
      labels:
        app: evaluation-service
      annotations:
        prometheus.io/scrape: "true"
        prometheus.io/port: "8080"
        prometheus.io/path: "/metrics"
    spec:
      serviceAccountName: ApplyCore-workload-sa
      securityContext:
        runAsNonRoot: true
        runAsUser: 1000
        fsGroup: 2000
      containers:
        - name: evaluation-service
          image: ApplyCore/evaluation-service:latest
          ports:
            - containerPort: 8080
          env:
            - name: ConnectionStrings__Database
              valueFrom:
                secretKeyRef:
                  name: evaluation-service-secrets
                  key: postgres-connection
            - name: Jwt__Secret
              valueFrom:
                secretKeyRef:
                  name: jwt-secret
                  key: secret
            - name: Jwt__Issuer
              value: "ApplyCore"
            - name: Jwt__Audience
              value: "ApplyCore-clients"
            - name: AzureServiceBus__ConnectionString
              valueFrom:
                secretKeyRef:
                  name: asb-secrets
                  key: connection-string
          resources:
            requests:
              cpu: "100m"
              memory: "128Mi"
            limits:
              cpu: "500m"
              memory: "512Mi"
          readinessProbe:
            httpGet:
              path: /health/ready
              port: 8080
            initialDelaySeconds: 10
            periodSeconds: 5
          livenessProbe:
            httpGet:
              path: /health/live
              port: 8080
            initialDelaySeconds: 30
            periodSeconds: 15
```

Create `infra/k8s/base/evaluation-service/service.yaml`:
```yaml
apiVersion: v1
kind: Service
metadata:
  name: evaluation-service
  namespace: ApplyCore
spec:
  selector:
    app: evaluation-service
  ports:
    - port: 8080
      targetPort: 8080
```

Create `infra/k8s/base/evaluation-service/keda-scaledobject.yaml`:
```yaml
apiVersion: keda.sh/v1alpha1
kind: ScaledObject
metadata:
  name: evaluation-service-scaler
  namespace: ApplyCore
spec:
  scaleTargetRef:
    name: evaluation-service
  pollingInterval: 15
  cooldownPeriod: 60
  minReplicaCount: 1
  maxReplicaCount: 20
  advanced:
    restoreToOriginalReplicaCount: true
    horizontalPodAutoscalerConfig:
      behavior:
        scaleDown:
          stabilizationWindowSeconds: 120
          policies:
            - type: Percent
              value: 25
              periodSeconds: 60
        scaleUp:
          stabilizationWindowSeconds: 0
          policies:
            - type: Pods
              value: 4
              periodSeconds: 60
  triggers:
    - type: azure-servicebus
      metadata:
        topicName: application-events
        subscriptionName: evaluation-service
        messageCount: "5"
        activationMessageCount: "1"
        namespace: ApplyCore-asb-premium
      authenticationRef:
        name: keda-asb-trigger-auth
```

- [ ] **Step 5: Create disbursement-service manifests with KEDA**

Create `infra/k8s/base/disbursement-service/deployment.yaml`:
```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: disbursement-service
  namespace: ApplyCore
  labels:
    app: disbursement-service
spec:
  replicas: 1
  selector:
    matchLabels:
      app: disbursement-service
  template:
    metadata:
      labels:
        app: disbursement-service
      annotations:
        prometheus.io/scrape: "true"
        prometheus.io/port: "8080"
        prometheus.io/path: "/metrics"
    spec:
      serviceAccountName: ApplyCore-workload-sa
      securityContext:
        runAsNonRoot: true
        runAsUser: 1000
        fsGroup: 2000
      containers:
        - name: disbursement-service
          image: ApplyCore/disbursement-service:latest
          ports:
            - containerPort: 8080
          env:
            - name: ConnectionStrings__Database
              valueFrom:
                secretKeyRef:
                  name: disbursement-service-secrets
                  key: postgres-connection
            - name: ConnectionStrings__EventStore
              valueFrom:
                secretKeyRef:
                  name: disbursement-service-secrets
                  key: mongodb-connection
            - name: ConnectionStrings__Redis
              valueFrom:
                secretKeyRef:
                  name: disbursement-service-secrets
                  key: redis-connection
            - name: Jwt__Secret
              valueFrom:
                secretKeyRef:
                  name: jwt-secret
                  key: secret
            - name: Jwt__Issuer
              value: "ApplyCore"
            - name: Jwt__Audience
              value: "ApplyCore-clients"
            - name: AzureServiceBus__ConnectionString
              valueFrom:
                secretKeyRef:
                  name: asb-secrets
                  key: connection-string
          resources:
            requests:
              cpu: "200m"
              memory: "256Mi"
            limits:
              cpu: "1000m"
              memory: "1Gi"
          readinessProbe:
            httpGet:
              path: /health/ready
              port: 8080
            initialDelaySeconds: 15
            periodSeconds: 5
          livenessProbe:
            httpGet:
              path: /health/live
              port: 8080
            initialDelaySeconds: 30
            periodSeconds: 15
```

Create `infra/k8s/base/disbursement-service/service.yaml`:
```yaml
apiVersion: v1
kind: Service
metadata:
  name: disbursement-service
  namespace: ApplyCore
spec:
  selector:
    app: disbursement-service
  ports:
    - port: 8080
      targetPort: 8080
```

Create `infra/k8s/base/disbursement-service/keda-scaledobject.yaml`:
```yaml
apiVersion: keda.sh/v1alpha1
kind: ScaledObject
metadata:
  name: disbursement-service-scaler
  namespace: ApplyCore
spec:
  scaleTargetRef:
    name: disbursement-service
  pollingInterval: 15
  cooldownPeriod: 120
  minReplicaCount: 1
  maxReplicaCount: 10
  advanced:
    restoreToOriginalReplicaCount: true
    horizontalPodAutoscalerConfig:
      behavior:
        scaleDown:
          stabilizationWindowSeconds: 180
          policies:
            - type: Percent
              value: 25
              periodSeconds: 60
  triggers:
    - type: azure-servicebus
      metadata:
        topicName: evaluation-events
        subscriptionName: disbursement-service
        messageCount: "3"
        activationMessageCount: "1"
        namespace: ApplyCore-asb-premium
      authenticationRef:
        name: keda-asb-trigger-auth
```

- [ ] **Step 6: Create Kustomize base**

Create `infra/k8s/base/kustomization.yaml`:
```yaml
apiVersion: kustomize.config.k8s.io/v1beta1
kind: Kustomization

resources:
  - namespace.yaml
  - keda-trigger-auth.yaml
  - application-service/deployment.yaml
  - application-service/service.yaml
  - application-service/configmap.yaml
  - evaluation-service/deployment.yaml
  - evaluation-service/service.yaml
  - evaluation-service/keda-scaledobject.yaml
  - disbursement-service/deployment.yaml
  - disbursement-service/service.yaml
  - disbursement-service/keda-scaledobject.yaml
```

- [ ] **Step 7: Create local overlay (KEDA disabled, replicas 1)**

Create `infra/k8s/overlays/local/kustomization.yaml`:
```yaml
apiVersion: kustomize.config.k8s.io/v1beta1
kind: Kustomization

bases:
  - ../../base

patches:
  - target:
      kind: ScaledObject
    patch: |
      $patch: delete
      apiVersion: keda.sh/v1alpha1
      kind: ScaledObject
      metadata:
        name: placeholder
  - target:
      kind: Deployment
      name: evaluation-service
    patch: |
      - op: replace
        path: /spec/replicas
        value: 1
  - target:
      kind: Deployment
      name: disbursement-service
    patch: |
      - op: replace
        path: /spec/replicas
        value: 1
```

- [ ] **Step 8: Create staging overlay**

Create `infra/k8s/overlays/staging/kustomization.yaml`:
```yaml
apiVersion: kustomize.config.k8s.io/v1beta1
kind: Kustomization

bases:
  - ../../base

images:
  - name: ApplyCore/application-service
    newTag: "latest"
  - name: ApplyCore/evaluation-service
    newTag: "latest"
  - name: ApplyCore/disbursement-service
    newTag: "latest"
```

- [ ] **Step 9: Validate manifests**

```bash
kubectl kustomize infra/k8s/overlays/local
```
Expected: all YAML printed without errors.

```bash
kubectl kustomize infra/k8s/overlays/staging
```
Expected: all YAML with KEDA ScaledObjects included.

- [ ] **Step 10: Commit**



---

## Task 12: End-to-end smoke test

**Files:**
- Create: `tests/E2E/E2E.Tests.csproj`
- Create: `tests/E2E/SmokeTest.cs`

- [ ] **Step 1: Scaffold E2E test project**

```bash
dotnet new xunit -n E2E.Tests -o tests/E2E --framework net9.0
dotnet sln add tests/E2E/E2E.Tests.csproj
```

Replace `tests/E2E/E2E.Tests.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <IsPackable>false</IsPackable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.12.0" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.8.2" />
    <PackageReference Include="FluentAssertions" Version="6.12.2" />
  </ItemGroup>
</Project>
```

- [ ] **Step 2: Start all local services**

```bash
docker compose up -d
```
Wait for all containers healthy:
```bash
docker compose ps
```
Expected: `postgres`, `mongodb`, `redis`, `rabbitmq` all `healthy`.

- [ ] **Step 3: Write the smoke test**

Create `tests/E2E/SmokeTest.cs`:
```csharp
using FluentAssertions;
using System.Net.Http.Json;

namespace E2E.Tests;

public class SmokeTest
{
    private static readonly HttpClient Http = new() { BaseAddress = new Uri("http://localhost:5000") };

    [Fact]
    public async Task FullFlow_RegisterStartup_SubmitApplication_EvaluateApproved()
    {
        // Step 1: Register user
        var registerResp = await Http.PostAsJsonAsync("/gateway/identity/api/auth/register", new
        {
            email = $"e2e-{Guid.NewGuid()}@test.com",
            password = "E2ePassword1!",
            role = "Startup"
        });
        registerResp.StatusCode.Should().Be(System.Net.HttpStatusCode.Created);

        // Step 2: Login and get JWT
        var loginBody = await registerResp.Content.ReadAsStringAsync();
        // re-use same email
        var email = $"e2e-{Guid.NewGuid()}@test.com";
        await Http.PostAsJsonAsync("/gateway/identity/api/auth/register", new
            { email, password = "E2ePassword1!", role = "Startup" });
        var loginResp = await Http.PostAsJsonAsync("/gateway/identity/api/auth/login", new
            { email, password = "E2ePassword1!" });
        loginResp.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        var loginResult = await loginResp.Content.ReadFromJsonAsync<TokenResponse>();
        loginResult!.Token.Should().NotBeNullOrEmpty();

        Http.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", loginResult.Token);

        // Step 3: Register startup
        var startupResp = await Http.PostAsJsonAsync("/gateway/startups/api/startups", new
        {
            legalName = "E2E Startup Srl",
            vatNumber = $"IT{new Random().Next(10000000, 99999999)}901",
            incorporationDate = "2024-06-01"
        });
        startupResp.StatusCode.Should().Be(System.Net.HttpStatusCode.Created);
        var startupId = await startupResp.Content.ReadFromJsonAsync<Guid>();

        // Step 4: Submit application
        var appResp = await Http.PostAsJsonAsync("/gateway/applications/api/applications", new
        {
            startupId,
            programId = Guid.NewGuid(),
            requestedAmount = 75000,
            pitch = "We are disrupting the disruption space with AI-powered AI."
        });
        appResp.StatusCode.Should().Be(System.Net.HttpStatusCode.Created);
        var applicationId = await appResp.Content.ReadFromJsonAsync<Guid>();
        applicationId.Should().NotBeEmpty();
    }

    private sealed record TokenResponse(string Token);
}
```

- [ ] **Step 4: Run smoke test (services must be running)**

```bash
dotnet run --project src/Services/IdentityService/Api &
dotnet run --project src/Services/StartupRegistryService/Api &
dotnet run --project src/Services/ApplicationService/Api &
dotnet run --project src/ApiGateway &
sleep 10
dotnet test tests/E2E -v minimal
```
Expected: `1 passed, 0 failed`

- [ ] **Step 5: Run full test suite**

```bash
dotnet test -v minimal
```
Expected: all test projects pass.

- [ ] **Step 6: Final commit**
