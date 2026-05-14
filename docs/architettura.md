# Architettura del Sistema ApplyCore

## Indice

1. [Panoramica generale](#1-panoramica-generale)
2. [Microservizi e responsabilità](#2-microservizi-e-responsabilità)
3. [Comunicazione tra servizi](#3-comunicazione-tra-servizi)
4. [Domain-Driven Design (DDD)](#4-domain-driven-design-ddd)
5. [CQRS](#5-cqrs)
6. [Saga Pattern](#6-saga-pattern)
7. [Pattern aggiuntivi](#7-pattern-aggiuntivi)
8. [Infrastruttura](#8-infrastruttura)
9. [Esempio di flusso completo](#9-esempio-di-flusso-completo)

---

## 1. Panoramica generale

Il sistema ApplyCore è una piattaforma per la gestione delle domande di incentivi per startup, costruita come architettura a microservizi. Ogni servizio è un bounded context autonomo con il proprio database, la propria logica di dominio e la propria comunicazione asincrona.

### Struttura delle cartelle

```
src/
├── ApiGateway/               # Entry point unico per i client
├── Services/
│   ├── ApplicationService/   # Domanda di incentivo
│   ├── DisbursementService/  # Erogazione del pagamento
│   ├── EvaluationService/    # Valutazione della domanda
│   ├── IdentityService/      # Autenticazione e JWT
│   ├── IncentiveProgramService/ # Catalogo programmi incentivo
│   ├── NotificationService/  # Notifiche agli utenti
│   └── StartupRegistryService/  # Anagrafica startup
└── SharedKernel/             # Astrazioni condivise (DDD base, Result, CQRS)
```

Ogni servizio segue internamente questa struttura a layer:

```
<Service>/
├── Api/            # Controller HTTP, endpoint REST
├── Application/    # Commands, Queries, Handlers, Consumers (MassTransit)
├── Domain/         # Aggregati, Value Object, Domain Events
├── Infrastructure/ # Persistenza, Event Store, migrazioni EF Core
└── Contracts/      # Integration Events pubblicati verso l'esterno
```

---

## 2. Microservizi e responsabilità

### API Gateway (porta 5000)

Punto di ingresso unico per tutti i client. Basato su **Ocelot**.

- Valida il JWT Bearer token su tutte le rotte (eccetto Identity)
- Instrada le richieste al servizio corretto tramite path matching
- Propaga l'header `X-Correlation-ID` per il distributed tracing
- Espone configurazioni separate per ambiente locale e Kubernetes (`ocelot.json`, `ocelot.k8s.json`)

Tabella di routing:

| Percorso upstream        | Servizio downstream          |
|--------------------------|------------------------------|
| `/gateway/identity/**`   | IdentityService :8080        |
| `/gateway/startups/**`   | StartupRegistryService :8080 |
| `/gateway/programs/**`   | IncentiveProgramService :8080|
| `/gateway/applications/**` | ApplicationService :8080   |
| `/gateway/evaluations/**`| EvaluationService :8080      |
| `/gateway/disbursements/**` | DisbursementService :8080 |

---

### Identity Service (porta 5001)

**Responsabilità:** autenticazione utenti, generazione e revoca di token JWT.

- Registrazione e login utenti con hashing della password
- Emissione di JWT con scadenza configurabile
- Blacklist dei token revocati su **Redis** (logout/invalidazione forzata)
- Non pubblica eventi di integrazione

**Database:** PostgreSQL (utenti) + Redis (token blacklist)

---

### Startup Registry Service (porta 5002)

**Responsabilità:** anagrafica delle startup che richiedono incentivi.

- Registrazione di una startup con validazione del numero di partita IVA (`VatNumber` Value Object)
- Lettura dei dati startup con cache su **Redis**
- Pubblica `StartupRegisteredIntegrationEvent` alla registrazione

**Database:** PostgreSQL (read model) + Redis (cache query)

---

### Incentive Program Service (porta 5003)

**Responsabilità:** catalogo dei programmi di incentivo disponibili.

- Gestione CRUD dei programmi incentivo
- Nessuna logica di dominio complessa — orientato principalmente alla lettura

**Database:** PostgreSQL

---

### Application Service (porta 5004)

**Responsabilità:** ciclo di vita completo di una domanda di incentivo.

- Invio della domanda (`Submit`), approvazione (`Approve`), rifiuto (`Reject`)
- **Event Sourcing:** ogni transizione di stato è registrata come domain event su MongoDB
- Il read model su PostgreSQL è aggiornato in sincrono con la scrittura
- Consuma `EvaluationCompletedIntegrationEvent` per aggiornare lo stato della domanda
- Pubblica `ApplicationSubmittedIntegrationEvent`

**Database:** PostgreSQL (read model) + MongoDB (event store)

---

### Evaluation Service (porta 5005)

**Responsabilità:** valutazione e scoring delle domande ricevute.

- Apre un caso di valutazione quando riceve `ApplicationSubmittedIntegrationEvent`
- Gestisce la transizione verso approvato/rifiutato con un punteggio
- Pubblica `EvaluationCompletedIntegrationEvent` al completamento

**Database:** PostgreSQL

---

### Disbursement Service

**Responsabilità:** orchestrazione del pagamento tramite **Saga**.

- Avviato da `EvaluationCompletedIntegrationEvent`
- Gestisce tre step sequenziali: verifica eleggibilità → approvazione legale → emissione pagamento
- Ogni step può fallire con compensazione automatica
- Pubblica `DisbursementCompletedIntegrationEvent` o `DisbursementFailedIntegrationEvent`

**Database:** PostgreSQL (read model) + MongoDB (event store) + Redis (stato saga)

---

### Notification Service

**Responsabilità:** invio notifiche all'utente in risposta agli eventi di dominio.

- Consuma eventi di integrazione da tutti gli altri servizi
- Implementa l'**Outbox Pattern**: salva la notifica su PostgreSQL nella stessa transazione, poi la invia in background ogni 5 secondi
- Garantisce la consegna anche in caso di crash del processo

**Database:** PostgreSQL (tabella outbox)

---

## 3. Comunicazione tra servizi

### Comunicazione sincrona (HTTP)

Usata solo dal client esterno verso l'API Gateway. I servizi non si chiamano direttamente tra loro via HTTP.

```
Client ──► API Gateway (JWT validation + routing) ──► Servizio target
```

### Comunicazione asincrona (RabbitMQ + MassTransit)

I servizi comunicano tra loro esclusivamente tramite **Integration Events** pubblicati su RabbitMQ. MassTransit gestisce la serializzazione JSON, la creazione degli exchange e la configurazione dei consumer.

#### Integration Events principali

| Evento                                  | Pubblicato da         | Consumato da                                      |
|-----------------------------------------|-----------------------|---------------------------------------------------|
| `StartupRegisteredIntegrationEvent`     | StartupRegistry       | NotificationService                               |
| `ApplicationSubmittedIntegrationEvent`  | ApplicationService    | EvaluationService, NotificationService            |
| `EvaluationCompletedIntegrationEvent`   | EvaluationService     | ApplicationService, DisbursementService (saga), NotificationService |
| `DisbursementCompletedIntegrationEvent` | DisbursementService   | ApplicationService, NotificationService           |
| `DisbursementFailedIntegrationEvent`    | DisbursementService   | ApplicationService, NotificationService           |

#### Comandi saga (orchestrazione interna al DisbursementService)

| Comando                      | Risposta attesa                              |
|------------------------------|----------------------------------------------|
| `IVerifyEligibilityCommand`  | `EligibilityVerified` / `EligibilityFailed`  |
| `IRequestLegalApprovalCommand` | `LegalApprovalGranted` / `LegalApprovalDenied` |
| `IEmitPaymentCommand`        | `PaymentEmitted` / `PaymentFailed`           |

---

## 4. Domain-Driven Design (DDD)

### SharedKernel

Libreria condivisa con le astrazioni base. Non contiene logica di business.

```csharp
// Radice aggregato
public abstract class AggregateRoot<TId>
{
    public TId Id { get; protected set; }
    public int Version { get; protected set; }
    public IReadOnlyList<DomainEvent> DomainEvents { get; }

    protected void RaiseDomainEvent(DomainEvent @event);
    protected abstract void Apply(DomainEvent @event);
    public void ClearDomainEvents();
}

// Evento di dominio
public abstract record DomainEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;
    public string EventType => GetType().Name;
}

// Value Object
public abstract record ValueObject;
```

### Aggregati per bounded context

| Servizio               | Aggregato          | Stato interno                                      |
|------------------------|--------------------|----------------------------------------------------|
| ApplicationService     | `Application`      | `Draft → Submitted → UnderReview → Approved/Rejected/DisbursementFailed` |
| DisbursementService    | `Disbursement`     | `Initiated → EligibilityVerified → LegalApproved → Completed/Failed` |
| EvaluationService      | `EvaluationCase`   | `Opened → InProgress → Approved/Rejected`          |
| IdentityService        | `User`             | credenziali e stato account                        |
| StartupRegistryService | `Startup`          | anagrafica e stato attivazione                     |
| IncentiveProgramService| `IncentiveProgram` | configurazione programma incentivo                 |

### Esempio: Application aggregate

```csharp
public sealed class Application : AggregateRoot<Guid>
{
    public Guid StartupId { get; private set; }
    public Guid ProgramId { get; private set; }
    public decimal RequestedAmount { get; private set; }
    public decimal? ApprovedAmount { get; private set; }
    public ApplicationStatus Status { get; private set; }

    // Factory method — unico punto di creazione
    public static Application Submit(Guid startupId, Guid programId, decimal amount, string pitch)
    {
        var app = new Application();
        app.RaiseDomainEvent(new ApplicationSubmitted(app.Id, startupId, programId, amount, pitch));
        return app;
    }

    // Comportamenti — modificano lo stato tramite eventi
    public void Approve(decimal approvedAmount) =>
        RaiseDomainEvent(new ApplicationApproved(Id, approvedAmount));

    public void Reject(string reason) =>
        RaiseDomainEvent(new ApplicationRejected(Id, reason));

    // Rehydration da event store
    protected override void Apply(DomainEvent @event)
    {
        switch (@event)
        {
            case ApplicationSubmitted e:
                StartupId = e.StartupId;
                Status = ApplicationStatus.Submitted;
                break;
            case ApplicationApproved e:
                ApprovedAmount = e.ApprovedAmount;
                Status = ApplicationStatus.Approved;
                break;
            // ...
        }
    }
}
```

### Value Objects

I Value Object incapsulano regole di validazione e non hanno identità propria:

```csharp
public sealed record VatNumber : ValueObject
{
    public string Value { get; }
    private VatNumber(string value) => Value = value;

    public static Result<VatNumber> Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length != 11)
            return Result.Failure<VatNumber>("Partita IVA non valida");
        return Result.Success(new VatNumber(value));
    }
}
```

### Event Sourcing

ApplicationService e DisbursementService utilizzano **Event Sourcing**: lo stato degli aggregati non viene salvato direttamente — vengono salvati solo gli eventi di dominio su MongoDB. Il read model su PostgreSQL viene aggiornato separatamente per le query.

```
Write path:  Aggregate → RaiseDomainEvent → AppendEventsAsync (MongoDB)
Read path:   ReadEventsAsync (MongoDB) → Rehydrate(events) → Aggregate ricostruito
Query path:  PostgreSQL read model (già proiettato)
```

Concorrenza ottimistica tramite indice univoco su `(StreamId, Version)` in MongoDB.

---

## 5. CQRS

Ogni servizio separa nettamente le operazioni di scrittura (Command) da quelle di lettura (Query) tramite **MediatR**.

### Commands (scrittura)

```csharp
// Definizione
public sealed record SubmitApplicationCommand(
    Guid StartupId, Guid ProgramId,
    decimal RequestedAmount, string Pitch) : ICommand<Guid>;

// Handler
public sealed class SubmitApplicationHandler(IApplicationRepository repository, IPublishEndpoint bus)
    : IRequestHandler<SubmitApplicationCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(SubmitApplicationCommand cmd, CancellationToken ct)
    {
        var app = Application.Submit(cmd.StartupId, cmd.ProgramId, cmd.RequestedAmount, cmd.Pitch);
        await repository.SaveAsync(app, ct);
        await bus.Publish(new ApplicationSubmittedIntegrationEvent(app.Id, ...), ct);
        return Result.Success(app.Id);
    }
}
```

### Queries (lettura)

```csharp
// Definizione
public sealed record GetApplicationQuery(Guid ApplicationId) : IQuery<ApplicationDto>;

// Handler — legge dal read model PostgreSQL
public sealed class GetApplicationHandler(IApplicationReadRepository repo)
    : IRequestHandler<GetApplicationQuery, Result<ApplicationDto>>
{
    public async Task<Result<ApplicationDto>> Handle(GetApplicationQuery query, CancellationToken ct)
    {
        var app = await repo.FindByIdAsync(query.ApplicationId, ct);
        if (app is null)
            return Result.Failure<ApplicationDto>("Domanda non trovata");
        return Result.Success(app.ToDto());
    }
}
```

### Pipeline MediatR

Prima che ogni handler venga eseguito, la pipeline applica automaticamente la validazione:

```csharp
public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var failures = validators
            .SelectMany(v => v.Validate(request).Errors)
            .Where(e => e != null)
            .ToList();

        if (failures.Any())
            throw new ValidationException(failures);

        return await next();
    }
}
```

### Result Pattern

Tutti i comandi e le query restituiscono `Result<T>` per gestire successo e fallimento senza eccezioni:

```csharp
var result = await mediator.Send(new SubmitApplicationCommand(...));

if (result.IsSuccess)
    return Ok(result.Value);
else
    return BadRequest(result.Error);
```

---

## 6. Saga Pattern

Il **DisbursementService** implementa una saga orchestrata tramite **MassTransit State Machine** per gestire il flusso di pagamento come transazione distribuita.

### Flusso della saga

```
EvaluationCompletedIntegrationEvent ricevuto
          │
          ▼
  [EligibilityVerification]
  Pubblica: IVerifyEligibilityCommand
          │
    ┌─────┴──────┐
    ▼            ▼
EligibilityVerified   EligibilityFailed
    │                      │
    ▼                      ▼
  [LegalApproval]    [Compensating]
  Pubblica:          Pubblica: DisbursementFailedIntegrationEvent
  IRequestLegalApprovalCommand
    │
  ┌─┴─────────────────┐
  ▼                   ▼
LegalApprovalGranted  LegalApprovalDenied
  │                        │
  ▼                        ▼
[PaymentEmission]     [Compensating]
Pubblica:             Pubblica: DisbursementFailedIntegrationEvent
IEmitPaymentCommand
  │
┌─┴────────────┐
▼              ▼
PaymentEmitted  PaymentFailed
  │                  │
  ▼                  ▼
[Final]         [Compensating]
Pubblica:       Pubblica: DisbursementFailedIntegrationEvent
DisbursementCompletedIntegrationEvent
```

### Stato della saga

```csharp
public sealed class DisbursementSagaState : SagaStateMachineInstance, ISagaVersion
{
    public Guid CorrelationId { get; set; }   // Collega tutti i messaggi della saga
    public string CurrentState { get; set; }
    public int Version { get; set; }
    public Guid ApplicationId { get; set; }
    public decimal ApprovedAmount { get; set; }
    public string? FailureReason { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}
```

Lo stato viene persistito su **Redis** tra un messaggio e l'altro, consentendo il recovery anche in caso di restart del servizio.

### Caratteristiche chiave

- **Correlation ID** — ogni messaggio della saga porta lo stesso `CorrelationId` per collegare i passi
- **Compensazione automatica** — qualsiasi fallimento transita nel branch `[Compensating]` senza rollback manuale
- **Idempotenza** — MassTransit garantisce che i messaggi duplicati non producano effetti doppi
- **Persistenza** — lo stato della saga sopravvive al riavvio del servizio (Redis)

---

## 7. Pattern aggiuntivi

### Outbox Pattern (NotificationService)

Garantisce che le notifiche vengano sempre inviate anche in caso di crash, senza messaggi duplicati:

1. Il consumer salva la notifica nella tabella `OutboxMessages` nella stessa transazione DB
2. Un background job legge le notifiche pendenti ogni 5 secondi (batch di 50)
3. Invia le notifiche (email, console in dev)
4. Marca il record come `IsSent = true`

```
RabbitMQ message → Consumer → INSERT OutboxMessage (PostgreSQL) ← transazione atomica
                                        │
                              Background processor (ogni 5s)
                                        │
                              Invia notifica → UPDATE IsSent=true
```

### Correlation ID (distributed tracing)

L'API Gateway genera un `X-Correlation-ID` univoco per ogni richiesta HTTP in entrata e lo propaga a tutti i servizi downstream. Questo permette di correlare i log tra servizi diversi per una singola operazione utente.

### Token Blacklist (Identity)

Redis mantiene una lista di JWT revocati con TTL pari alla scadenza del token. Ogni servizio (tramite il middleware di autenticazione) verifica che il token non sia nella blacklist prima di autorizzare la richiesta.

---

## 8. Infrastruttura

### Database per servizio

| Servizio               | PostgreSQL | MongoDB       | Redis              |
|------------------------|------------|---------------|--------------------|
| IdentityService        | Utenti     | —             | Token blacklist     |
| StartupRegistryService | Read model | —             | Cache query        |
| IncentiveProgramService| Read model | —             | —                  |
| ApplicationService     | Read model | Event store   | —                  |
| EvaluationService      | Read model | —             | —                  |
| DisbursementService    | Read model | Event store   | Stato saga         |
| NotificationService    | Outbox     | —             | —                  |

### Docker Compose (sviluppo locale)

```yaml
# Istanze condivise tra tutti i servizi
postgres:   5432   # PostgreSQL 16 — database relazionale
mongo:      27017  # MongoDB 7 — event store
redis:      6379   # Redis 7 — cache, blacklist, stato saga
rabbitmq:   5672   # RabbitMQ 3.13 — message broker
            15672  # Management UI
```

### Kubernetes (produzione)

I servizi sono deployati su Kubernetes con:

- **Namespace dedicato:** `ApplyCore`
- **Resource limits:** CPU 100m–500m, Memory 128Mi–512Mi
- **Security context:** container non-root (user `appuser:1000`)
- **Health checks:**
  - Readiness probe: `GET /health/ready` (ritardo iniziale 10s, intervallo 5s)
  - Liveness probe: `GET /health/live` (ritardo iniziale 30s, intervallo 15s)
- **Auto-scaling (KEDA):** scaling basato sul numero di messaggi in coda su Azure Service Bus (min 1, max 10 repliche)
- **Monitoring:** scraping Prometheus su `/metrics`
- **Configurazione:** Kustomize con overlay per `local`, `staging`, `production`

---

## 9. Esempio di flusso completo

**Scenario:** una startup invia una domanda di incentivo

```
1. Client
   POST /gateway/applications/submit
   Authorization: Bearer {jwt}
   X-Correlation-ID: abc-123

2. API Gateway
   ├─ Valida JWT
   ├─ Propaga X-Correlation-ID
   └─ Instrada ad ApplicationService

3. ApplicationService — SubmitApplicationHandler (CQRS Command)
   ├─ ValidationBehavior (FluentValidation) — valida input
   ├─ Application.Submit() — crea aggregato, solleva ApplicationSubmitted (domain event)
   ├─ Repository.SaveAsync():
   │   ├─ AppendEventsAsync (MongoDB) — persiste event stream
   │   └─ INSERT in PostgreSQL — aggiorna read model
   └─ Pubblica ApplicationSubmittedIntegrationEvent → RabbitMQ

4. RabbitMQ distribuisce l'evento

   ├─ EvaluationService.ApplicationSubmittedConsumer
   │   └─ Apre EvaluationCase → salva su PostgreSQL

   └─ NotificationService.ApplicationSubmittedConsumer
       └─ Salva OutboxMessage su PostgreSQL

5. NotificationService — background job (ogni 5s)
   └─ Legge OutboxMessage → invia notifica → marca IsSent=true

6. Valutatore completa la valutazione (endpoint admin EvaluationService)
   └─ Pubblica EvaluationCompletedIntegrationEvent → RabbitMQ

7. RabbitMQ distribuisce EvaluationCompleted

   ├─ ApplicationService.EvaluationCompletedConsumer
   │   └─ Application.Approve(amount) → aggiorna stato

   ├─ DisbursementService — avvia Saga
   │   ├─ [EligibilityVerification] → IVerifyEligibilityCommand
   │   ├─ [LegalApproval] → IRequestLegalApprovalCommand
   │   ├─ [PaymentEmission] → IEmitPaymentCommand
   │   └─ Pubblica DisbursementCompletedIntegrationEvent

   └─ NotificationService
       └─ Notifica "valutazione completata"

8. ApplicationService.DisbursementCompletedConsumer
   └─ Application.MarkDisbursed() → stato finale
```

---

## Principi architetturali applicati

| Principio           | Dove applicato                                                            |
|---------------------|---------------------------------------------------------------------------|
| **DDD**             | Aggregati, Value Object, Domain Events, bounded context per ogni servizio |
| **CQRS**            | Comandi e query separati con MediatR, read model dedicato su PostgreSQL    |
| **Event Sourcing**  | ApplicationService e DisbursementService — stato ricostruito dagli eventi |
| **Saga Pattern**    | DisbursementService — transazione distribuita con compensazione automatica |
| **Outbox Pattern**  | NotificationService — consegna garantita delle notifiche                  |
| **Result Pattern**  | Tutti i layer — gestione errori senza eccezioni (railway-oriented)        |
| **API Gateway**     | Ocelot — single entry point, JWT, routing, correlation ID                 |
| **Async Messaging** | RabbitMQ + MassTransit — disaccoppiamento tra servizi                     |
| **Event-driven**    | I servizi reagiscono agli eventi, non si chiamano direttamente            |
