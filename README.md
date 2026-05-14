# ApplyCore

ApplyCore is a backend platform that manages the end-to-end lifecycle of incentive program applications for startups. It is built as a set of independent microservices using .NET 9, following Domain-Driven Design (DDD) and event-driven architecture principles.

## What it does

The platform allows startups to discover open incentive programs, submit funding applications with a pitch and a requested amount, and receive a decision after evaluation. Approved applications trigger an automated disbursement flow. All significant state transitions are communicated across services via domain events.

## Services

| Service | Port | Responsibility |
|---|---|---|
| **API Gateway** | 5000 | Single entry point; routes requests and enforces JWT authentication via Ocelot |
| **IdentityService** | 5001 | User registration and JWT issuance |
| **StartupRegistryService** | 5002 | Startup onboarding and registry (legal name, VAT number) |
| **IncentiveProgramService** | 5003 | Creation and lifecycle management of incentive programs (open / suspended / closed) |
| **ApplicationService** | 5004 | Application submission, approval, and rejection; event-sourced aggregate |
| **EvaluationService** | 5005 | Scoring and evaluation of submitted applications |
| **DisbursementService** | 5006 | Fund disbursement upon application approval |
| **NotificationService** | 5007 | Delivers notifications triggered by domain events |

A shared `SharedKernel` library provides base classes for aggregates, domain events, and observability helpers used by all services.

## Architecture

- **Pattern**: Clean Architecture with DDD aggregates and domain events
- **Messaging**: RabbitMQ for asynchronous inter-service communication
- **Databases**: PostgreSQL (write side), MongoDB (read side / projections for ApplicationService and DisbursementService), Redis (caching and distributed sessions)
- **Observability**: OpenTelemetry traces and logs exported to the .NET Aspire Dashboard; structured JSON logging via Serilog
- **Auth**: JWT Bearer tokens validated at the gateway and propagated to downstream services

## Tech stack

- .NET 9 / ASP.NET Core
- Entity Framework Core + PostgreSQL
- MongoDB
- Redis (StackExchange.Redis)
- RabbitMQ (MassTransit)
- Ocelot (API Gateway)
- Serilog + OpenTelemetry
- xUnit (unit and E2E tests)
- Docker / Docker Compose

## Running locally

### Prerequisites

- Docker Desktop
- .NET 9 SDK (for local development without Docker)

### Start infrastructure and services

```bash
# Create the secrets folder and populate the required files
mkdir secrets
echo "your_pg_password"       > secrets/pg_password.txt
echo "your_mongo_password"    > secrets/mongo_password.txt
echo "your_redis_password"    > secrets/redis_password.txt
echo "your_rabbitmq_password" > secrets/rabbitmq_password.txt

# Copy and fill in environment variables
cp .env.example .env   # edit JWT_SECRET, RABBITMQ_USER, etc.

# Start everything
docker compose up --build
```

The API Gateway will be available at `http://localhost:5000`.  
The Aspire Dashboard (traces, logs, metrics) is at `http://localhost:18888`.

### Running tests

```bash
dotnet test ApplyCore.sln
```

## Service ports (local)

| Service | URL |
|---|---|
| API Gateway | http://localhost:5000 |
| IdentityService | http://localhost:5001 |
| StartupRegistryService | http://localhost:5002 |
| IncentiveProgramService | http://localhost:5003 |
| ApplicationService | http://localhost:5004 |
| EvaluationService | http://localhost:5005 |
| DisbursementService | http://localhost:5006 |
| NotificationService | http://localhost:5007 |
| Aspire Dashboard | http://localhost:18888 |
| RabbitMQ Management | http://localhost:15672 |
