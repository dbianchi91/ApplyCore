# ApplyCore — Startup Incentives Backend: Design Specification

**Date:** 2026-05-11  
**Status:** Approved  
**Author:** Claude Code (brainstorming session)

---

## 1. Overview

A microservices backend that simulates the incentive lifecycle for innovative startups — from program discovery through application submission, evaluation, and disbursement. The system is designed as a portfolio/demo project showcasing advanced architectural patterns: DDD, CQRS, Event Sourcing, Saga Pattern, Azure Service Bus, KEDA, Docker, and Kubernetes.

---

## 2. Bounded Contexts & Services

Seven independent microservices plus an API Gateway:

| Service | Responsibility | Key Patterns |
|---|---|---|
| **IdentityService** | JWT authentication, user/role management | — |
| **StartupRegistryService** | Startup profiles, documents, onboarding | DDD, CQRS |
| **IncentiveProgramService** | Incentive program catalog, eligibility rules | DDD, CQRS |
| **ApplicationService** | Application submission, status state machine | DDD, CQRS, Event Sourcing |
| **EvaluationService** | Evaluation committees, scoring, outcomes | DDD, CQRS |
| **DisbursementService** | Incentive disbursement in tranches | DDD, CQRS, Event Sourcing, Saga |
| **NotificationService** | Email/push on every status change | Choreography consumer |
| **ApiGateway** | Routing, JWT validation, rate limiting | Ocelot |

---

## 3. Solution Structure

```
ApplyCore/
├── src/
│   ├── ApiGateway/
│   ├── SharedKernel/
│   └── Services/
│       ├── IdentityService/
│       ├── StartupRegistryService/
│       ├── IncentiveProgramService/
│       ├── ApplicationService/
│       ├── EvaluationService/
│       ├── DisbursementService/
│       └── NotificationService/
├── infra/
│   ├── docker/
│   └── k8s/
│       ├── base/
│       └── overlays/
│           ├── local/
│           └── staging/
├── docker-compose.yml
└── ApplyCore.sln
```

### Internal Structure Per Service (Vertical Slices)

```
ServiceName/
├── Api/
│   ├── Controllers/
│   └── Program.cs
├── Application/
│   ├── Commands/
│   │   └── FeatureName/
│   │       ├── FeatureNameCommand.cs
│   │       ├── FeatureNameHandler.cs
│   │       └── FeatureNameValidator.cs
│   ├── Queries/
│   │   └── FeatureName/
│   │       ├── FeatureNameQuery.cs
│   │       └── FeatureNameHandler.cs
│   └── Sagas/               ← DisbursementService only
├── Domain/
│   ├── Aggregates/
│   ├── ValueObjects/
│   ├── Events/
│   └── Exceptions/
├── Infrastructure/
│   ├── Persistence/         ← EF Core + PostgreSQL (read models)
│   ├── EventStore/          ← MongoDB driver
│   ├── Messaging/           ← MassTransit consumers/publishers
│   └── Cache/               ← StackExchange.Redis
└── Contracts/               ← Integration Events (shared across services)
```

---

## 4. Data Architecture

### Database per Service

| Service | Primary DB | Event Store | Cache |
|---|---|---|---|
| IdentityService | PostgreSQL | — | Redis (token blacklist) |
| StartupRegistryService | PostgreSQL | — | Redis (startup profile) |
| IncentiveProgramService | PostgreSQL | — | Redis (program catalog, 1h TTL) |
| ApplicationService | PostgreSQL (read model) | MongoDB | Redis (application state) |
| EvaluationService | PostgreSQL | — | — |
| DisbursementService | PostgreSQL (read model) | MongoDB | Redis (saga state) |
| NotificationService | PostgreSQL (outbox) | — | — | ← Transactional Outbox |

### PostgreSQL Key Schemas

```sql
-- StartupRegistryService
CREATE TABLE startups (
    id UUID PRIMARY KEY,
    legal_name VARCHAR(255) NOT NULL,
    vat_number VARCHAR(20) UNIQUE NOT NULL,
    incorporation_date DATE,
    status VARCHAR(50),           -- Active, Suspended, Dissolved
    created_at TIMESTAMPTZ DEFAULT NOW()
);

-- IncentiveProgramService
CREATE TABLE incentive_programs (
    id UUID PRIMARY KEY,
    code VARCHAR(50) UNIQUE NOT NULL,
    title VARCHAR(255) NOT NULL,
    total_budget NUMERIC(15,2) NOT NULL,
    deadline DATE NOT NULL,
    status VARCHAR(50) NOT NULL    -- Open, Closed, Suspended
);

-- ApplicationService (read model — projected from events)
CREATE TABLE applications (
    id UUID PRIMARY KEY,
    startup_id UUID NOT NULL,
    program_id UUID NOT NULL,
    status VARCHAR(50) NOT NULL,   -- Draft, Submitted, UnderReview, Approved, Rejected, DisbursementFailed
    submitted_at TIMESTAMPTZ,
    version INT NOT NULL DEFAULT 0
);

-- DisbursementService (read model)
CREATE TABLE disbursements (
    id UUID PRIMARY KEY,
    application_id UUID NOT NULL,
    total_amount NUMERIC(15,2) NOT NULL,
    status VARCHAR(50) NOT NULL,   -- Pending, InProgress, Completed, Failed
    current_tranche INT NOT NULL DEFAULT 0
);
```

### MongoDB Event Store

All domain events for `ApplicationService` and `DisbursementService` are appended to a single `events` collection. Aggregates are rehydrated by replaying their stream. Optimistic concurrency is enforced via a unique index on `(streamId, version)`.

```json
{
  "_id": "ObjectId",
  "streamId": "application-{aggregateId}",
  "version": 3,
  "eventType": "ApplicationSubmitted",
  "occurredAt": "2026-05-11T10:00:00Z",
  "payload": {
    "applicationId": "uuid",
    "startupId": "uuid",
    "programId": "uuid",
    "requestedAmount": 50000.00
  },
  "metadata": {
    "correlationId": "uuid",
    "causationId": "uuid",
    "userId": "uuid"
  }
}
```

### Redis Key Patterns

| Key Pattern | TTL | Purpose |
|---|---|---|
| `startup:{id}:profile` | 5 min | Cached startup profile |
| `program:{id}:catalog` | 1 hour | Incentive program list |
| `application:{id}:state` | 1 min | Hot state for in-flight applications |
| `token:blacklist:{jti}` | Until token expiry | Revoked JWT tokens |
| `saga:{correlationId}:state` | 30 min | Disbursement saga checkpoint |

---

## 5. Messaging & Event Flows

### Azure Service Bus Premium — Topology

```
Topics:
├── startup-events
│   └── Subscription: notification-service
├── application-events
│   ├── Subscription: evaluation-service
│   └── Subscription: notification-service
├── evaluation-events
│   ├── Subscription: application-service   ← updates status to Approved/Rejected
│   ├── Subscription: disbursement-service  ← starts Saga on Approved outcome
│   └── Subscription: notification-service
└── disbursement-events
    ├── Subscription: application-service   ← updates status to DisbursementFailed/Completed
    └── Subscription: notification-service

Queues (Saga commands — point-to-point):
├── disbursement-verify-eligibility
├── disbursement-legal-approval
├── disbursement-emit-payment
└── disbursement-compensate
```

ASB Premium provides: VNet integration, message sessions (MassTransit saga correlation), dedicated capacity (KEDA triggers), and 1MB+ message payloads.

### Choreography Flows (simple events)

```
[ApplicationService]
    │ → application-events :: ApplicationSubmitted
    ├──► [EvaluationService]     creates EvaluationCase
    │        │ → evaluation-events :: EvaluationCompleted
    │        └──► [DisbursementService]  starts Saga
    └──► [NotificationService]   sends "Application received" email

[EvaluationService]
    │ → evaluation-events :: EvaluationCompleted
    └──► [NotificationService]   sends "Evaluation outcome" email

[StartupRegistryService]
    │ → startup-events :: StartupRegistered
    └──► [NotificationService]   sends "Welcome" email
```

### Integration Event Contracts

Defined in each service's `Contracts/` project:

```csharp
// ApplicationService/Contracts
public record ApplicationSubmitted(
    Guid ApplicationId,
    Guid StartupId,
    Guid ProgramId,
    decimal RequestedAmount,
    DateTimeOffset SubmittedAt
);

public record ApplicationApproved(
    Guid ApplicationId,
    Guid StartupId,
    decimal ApprovedAmount,
    DateTimeOffset ApprovedAt
);

// EvaluationService/Contracts
public record EvaluationCompleted(
    Guid EvaluationId,
    Guid ApplicationId,
    EvaluationOutcome Outcome,   // Approved | Rejected | PendingRevision
    decimal Score,
    DateTimeOffset CompletedAt
);
```

---

## 6. Disbursement Saga (MassTransit StateMachine)

### Trigger

`EvaluationCompleted` with `Outcome = Approved` starts the saga. Correlated by `ApplicationId`.

### State Machine

```
Initial
  └─► EligibilityVerification
        ├─► LegalApproval
        │     ├─► PaymentEmission
        │     │     ├─► Completed ✓
        │     │     └─► Failed ──► Compensating ──► Compensated
        │     └─► Failed ──► Compensating ──► Compensated
        └─► Failed ──► Compensating ──► Compensated
```

### Saga State

```csharp
public class DisbursementSagaState : SagaStateMachineInstance
{
    public Guid CorrelationId { get; set; }
    public string CurrentState { get; set; }
    public Guid ApplicationId { get; set; }
    public decimal ApprovedAmount { get; set; }
    public string FailureReason { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}
```

Saga state persisted in **Redis** via MassTransit Redis saga repository (`saga:disbursement:{correlationId}`, TTL 30 min).

### Compensation

On failure, the saga publishes `DisbursementFailed`. Each downstream service self-compensates via choreography:
- **NotificationService** → rejection notification to startup
- **ApplicationService** → status updated to `DisbursementFailed`
- **EvaluationService** → outcome logged for audit

No distributed transactions. Each service owns its rollback.

---

## 7. Docker, Kubernetes & KEDA

### Dockerfile (per service — best practice)

Multi-stage build, non-root user, minimal `aspnet:9.0` runtime image.

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["Api/Api.csproj", "Api/"]
# ... copy remaining projects
RUN dotnet restore "Api/Api.csproj"
COPY . .
RUN dotnet publish "Api/Api.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
USER appuser
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Api.dll"]
```

### Kubernetes Manifest Best Practices

Every Deployment includes:
- `securityContext`: `runAsNonRoot: true`, `runAsUser: 1000`
- `resources`: `requests` and `limits` for CPU and memory
- `readinessProbe`: HTTP GET `/health/ready`
- `livenessProbe`: HTTP GET `/health/live`
- Environment variables from `ConfigMap` and `Secret` references only (no hardcoded values)
- Prometheus scrape annotations

Kubernetes secrets are mounted via CSI Secrets Store driver (Azure Key Vault integration for staging).

### KEDA ScaledObjects

EvaluationService and DisbursementService scale on ASB subscription message count:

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
---
apiVersion: keda.sh/v1alpha1
kind: TriggerAuthentication
metadata:
  name: keda-asb-trigger-auth
  namespace: ApplyCore
spec:
  podIdentity:
    provider: azure-workload   # Workload Identity — no secrets in manifests
```

---

## 8. SharedKernel & Cross-Cutting Concerns

### SharedKernel Abstractions

```csharp
// Base classes: AggregateRoot<TId>, Entity<TId>, ValueObject (record)
// Result<T> monad for error handling without exceptions
// ICommand, IQuery<T> marker interfaces for MediatR
// DomainEvent base record with EventId + OccurredAt
```

### Transactional Outbox (NotificationService)

`NotificationService` never calls an external email/push provider directly inside a message handler. Instead, it writes to a local `outbox` PostgreSQL table in the same transaction as the handler, then a background `OutboxProcessor` reads unsent rows and dispatches them. This prevents duplicate sends on consumer retries and ensures at-least-once delivery with idempotency keys.

### MediatR Pipeline Behaviors (every service)

1. **LoggingBehavior** — structured log with request name + elapsed ms
2. **ValidationBehavior** — FluentValidation runs before every handler; throws on failure
3. **PerformanceBehavior** — warns if handler exceeds 500ms threshold

### Health Checks

Every service exposes:
- `GET /health/live` — liveness (process alive, no dependency checks)
- `GET /health/ready` — readiness (PostgreSQL + MongoDB + Redis + ASB all healthy)

### Observability

| Concern | Technology |
|---|---|
| Structured logging | Serilog + JSON console + Seq sink |
| Correlation ID | Propagated via `X-Correlation-ID` header through all services |
| Metrics | OpenTelemetry → Prometheus exporter |
| Tracing | OpenTelemetry → OTLP exporter (Jaeger/Zipkin compatible) |
| Dashboards | Grafana (Prometheus datasource) |

---

## 9. Technology Stack

| Concern | Technology |
|---|---|
| Runtime | .NET 9, ASP.NET Core, C# 13 |
| CQRS / Mediator | MediatR 12 |
| Validation | FluentValidation |
| ORM (read models) | EF Core 9 + Npgsql |
| Event Store | MongoDB.Driver 3.x |
| Saga / Messaging | MassTransit 8 + Azure Service Bus |
| Caching | StackExchange.Redis |
| Auth | ASP.NET Core Identity + JWT Bearer |
| API Gateway | Ocelot |
| Logging | Serilog + Seq |
| Metrics/Tracing | OpenTelemetry + Prometheus + Grafana |
| Containerization | Docker (multi-stage, non-root) |
| Orchestration | Kubernetes + Kustomize (AKS-ready) |
| Autoscaling | KEDA 2.x (ASB trigger + Workload Identity) |

---

## 10. Key Design Decisions

| Decision | Choice | Rationale |
|---|---|---|
| Saga approach | Hybrid (orchestration for Disbursement, choreography for notifications) | Critical flows need explicit state tracking; simple events don't need an orchestrator |
| Event store | MongoDB (not EventStoreDB) | Simpler operational setup for portfolio; same conceptual model |
| Saga state | Redis (not PostgreSQL) | Fast TTL-based cleanup, MassTransit native support |
| Auth | Ocelot + JWT (not Azure API Management) | Self-contained, Docker-runnable, no external Azure dependency for local dev |
| KEDA auth | Workload Identity (not connection string in Secret) | Zero-secret approach; production-grade security |
| Vertical Slices | One folder per feature, not per layer | Each feature is independently readable and modifiable |

## 11. rules
no git commit or push