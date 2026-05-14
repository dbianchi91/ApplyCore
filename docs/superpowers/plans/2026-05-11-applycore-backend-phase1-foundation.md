# ApplyCore Backend — Phase 1: Foundation & Identity

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Scaffold the full solution structure, SharedKernel DDD primitives, local dev infrastructure (docker-compose with RabbitMQ for local, ASB for cloud), IdentityService with JWT, and Ocelot ApiGateway.

**Architecture:** Each service is an independent .NET 9 solution with Vertical Slices (Command/Query/Handler per folder). SharedKernel provides AggregateRoot, DomainEvent, ValueObject, Result<T>, and MediatR interfaces. Local dev uses RabbitMQ; Kubernetes uses Azure Service Bus — MassTransit abstracts both.

**Tech Stack:** .NET 9, ASP.NET Core, MediatR 12, FluentValidation, EF Core 9 + Npgsql, MassTransit 8, StackExchange.Redis, MongoDB.Driver, Serilog, OpenTelemetry, Ocelot, xUnit, FluentAssertions, NSubstitute

---

## Task 1: Solution scaffold

**Files:**
- Create: `ApplyCore.sln`
- Create: `src/SharedKernel/SharedKernel.csproj`
- Create: `src/SharedKernel/Domain/AggregateRoot.cs`
- Create: `src/SharedKernel/Domain/DomainEvent.cs`
- Create: `src/SharedKernel/Domain/ValueObject.cs`
- Create: `src/SharedKernel/Application/ICommand.cs`
- Create: `src/SharedKernel/Application/IQuery.cs`
- Create: `src/SharedKernel/Application/Result.cs`
- Create: `src/SharedKernel/Infrastructure/IEventStore.cs`
- Create: `tests/SharedKernel.Tests/SharedKernel.Tests.csproj`
- Create: `tests/SharedKernel.Tests/Domain/AggregateRootTests.cs`
- Create: `tests/SharedKernel.Tests/Application/ResultTests.cs`

- [ ] **Step 1: Create solution and SharedKernel project**

```bash
dotnet new sln -n ApplyCore
dotnet new classlib -n SharedKernel -o src/SharedKernel --framework net9.0
dotnet sln add src/SharedKernel/SharedKernel.csproj
dotnet new xunit -n SharedKernel.Tests -o tests/SharedKernel.Tests --framework net9.0
dotnet sln add tests/SharedKernel.Tests/SharedKernel.Tests.csproj
```

- [ ] **Step 2: Configure SharedKernel.csproj**

Replace content of `src/SharedKernel/SharedKernel.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>SharedKernel</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="MediatR" Version="12.4.1" />
  </ItemGroup>
</Project>
```

- [ ] **Step 3: Configure SharedKernel.Tests.csproj**

Replace content of `tests/SharedKernel.Tests/SharedKernel.Tests.csproj`:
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
    <ProjectReference Include="..\..\src\SharedKernel\SharedKernel.csproj" />
  </ItemGroup>
</Project>
```

- [ ] **Step 4: Write failing tests for AggregateRoot**

Create `tests/SharedKernel.Tests/Domain/AggregateRootTests.cs`:
```csharp
using FluentAssertions;
using SharedKernel.Domain;

namespace SharedKernel.Tests.Domain;

public class AggregateRootTests
{
    private sealed class TestAggregate : AggregateRoot<Guid>
    {
        public TestAggregate() => Id = Guid.NewGuid();
        public void DoSomething() => RaiseDomainEvent(new TestEvent());
        protected override void Apply(DomainEvent domainEvent) { }
    }

    private sealed record TestEvent : DomainEvent;

    [Fact]
    public void RaiseDomainEvent_AddsEventToDomainEvents()
    {
        var aggregate = new TestAggregate();
        aggregate.DoSomething();
        aggregate.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<TestEvent>();
    }

    [Fact]
    public void RaiseDomainEvent_IncrementsVersion()
    {
        var aggregate = new TestAggregate();
        aggregate.DoSomething();
        aggregate.Version.Should().Be(1);
    }

    [Fact]
    public void ClearDomainEvents_EmptiesCollection()
    {
        var aggregate = new TestAggregate();
        aggregate.DoSomething();
        aggregate.ClearDomainEvents();
        aggregate.DomainEvents.Should().BeEmpty();
    }
}
```

- [ ] **Step 5: Write failing tests for Result**

Create `tests/SharedKernel.Tests/Application/ResultTests.cs`:
```csharp
using FluentAssertions;
using SharedKernel.Application;

namespace SharedKernel.Tests.Application;

public class ResultTests
{
    [Fact]
    public void Success_IsSuccess_True() =>
        Result.Success().IsSuccess.Should().BeTrue();

    [Fact]
    public void Failure_IsFailure_True_And_HasError()
    {
        var result = Result.Failure("oops");
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be("oops");
    }

    [Fact]
    public void Success_T_CarriesValue()
    {
        var result = Result.Success(42);
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(42);
    }

    [Fact]
    public void Failure_T_HasNoValue_AndError()
    {
        var result = Result.Failure<int>("bad");
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be("bad");
    }
}
```

- [ ] **Step 6: Run tests — expect FAIL (types not defined yet)**

```bash
dotnet test tests/SharedKernel.Tests -v minimal
```
Expected: build errors — `AggregateRoot`, `DomainEvent`, `Result` not found.

- [ ] **Step 7: Implement DomainEvent**

Create `src/SharedKernel/Domain/DomainEvent.cs`:
```csharp
namespace SharedKernel.Domain;

public abstract record DomainEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;
    public string EventType => GetType().Name;
}
```

- [ ] **Step 8: Implement AggregateRoot**

Create `src/SharedKernel/Domain/AggregateRoot.cs`:
```csharp
namespace SharedKernel.Domain;

public abstract class AggregateRoot<TId>
{
    private readonly List<DomainEvent> _domainEvents = [];

    public TId Id { get; protected set; } = default!;
    public int Version { get; protected set; }

    public IReadOnlyList<DomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void RaiseDomainEvent(DomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
        Apply(domainEvent);
        Version++;
    }

    protected abstract void Apply(DomainEvent domainEvent);
    public void ClearDomainEvents() => _domainEvents.Clear();
}
```

- [ ] **Step 9: Implement ValueObject**

Create `src/SharedKernel/Domain/ValueObject.cs`:
```csharp
namespace SharedKernel.Domain;

public abstract record ValueObject;
```

- [ ] **Step 10: Implement Result**

Create `src/SharedKernel/Application/Result.cs`:
```csharp
namespace SharedKernel.Application;

public class Result
{
    public bool IsSuccess { get; }
    public string Error { get; }
    public bool IsFailure => !IsSuccess;

    protected Result(bool isSuccess, string error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public static Result Success() => new(true, string.Empty);
    public static Result Failure(string error) => new(false, error);
    public static Result<T> Success<T>(T value) => new(value, true, string.Empty);
    public static Result<T> Failure<T>(string error) => new(default!, false, error);
}

public sealed class Result<T> : Result
{
    public T Value { get; }
    internal Result(T value, bool isSuccess, string error) : base(isSuccess, error) => Value = value;
}
```

- [ ] **Step 11: Implement ICommand and IQuery**

Create `src/SharedKernel/Application/ICommand.cs`:
```csharp
using MediatR;

namespace SharedKernel.Application;

public interface ICommand : IRequest<Result>;
public interface ICommand<TResponse> : IRequest<Result<TResponse>>;
public interface IQuery<TResponse> : IRequest<Result<TResponse>>;
```

- [ ] **Step 12: Implement IEventStore**

Create `src/SharedKernel/Infrastructure/IEventStore.cs`:
```csharp
using SharedKernel.Domain;

namespace SharedKernel.Infrastructure;

public interface IEventStore
{
    Task AppendEventsAsync(string streamId, int expectedVersion,
        IEnumerable<DomainEvent> events, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DomainEvent>> ReadEventsAsync(string streamId,
        CancellationToken cancellationToken = default);
}
```

- [ ] **Step 13: Delete generated Class1.cs stubs**

```bash
rm src/SharedKernel/Class1.cs 2>/dev/null || true
rm tests/SharedKernel.Tests/UnitTest1.cs 2>/dev/null || true
```

- [ ] **Step 14: Run tests — expect PASS**

```bash
dotnet test tests/SharedKernel.Tests -v minimal
```
Expected: `4 passed, 0 failed`

- [ ] **Step 15: Commit**




---

## Task 2: Local dev infrastructure (docker-compose)

**Files:**
- Create: `docker-compose.yml`
- Create: `docker-compose.override.yml`
- Create: `.env.example`
- Create: `secrets/pg_password.txt` (gitignored)
- Create: `.gitignore`

- [ ] **Step 1: Create .gitignore**

Create `.gitignore`:
```
bin/
obj/
.vs/
*.user
secrets/
.env
```

- [ ] **Step 2: Create .env.example**

Create `.env.example`:
```
POSTGRES_PASSWORD=dev_password_change_me
REDIS_PASSWORD=dev_redis_pw
RABBITMQ_USER=ApplyCore
RABBITMQ_PASSWORD=dev_rabbit_pw
JWT_SECRET=dev-jwt-secret-at-least-32-chars-long!!
```

Copy to `.env` and fill in values:
```bash
cp .env.example .env
mkdir -p secrets
echo "dev_password_change_me" > secrets/pg_password.txt
```

- [ ] **Step 3: Create docker-compose.yml**

Create `docker-compose.yml`:
```yaml
version: "3.9"

services:
  postgres:
    image: postgres:16-alpine
    environment:
      POSTGRES_PASSWORD_FILE: /run/secrets/pg_password
      POSTGRES_USER: ApplyCore
    secrets:
      - pg_password
    ports:
      - "5432:5432"
    volumes:
      - postgres_data:/var/lib/postgresql/data
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U ApplyCore"]
      interval: 5s
      timeout: 5s
      retries: 10

  mongodb:
    image: mongo:7
    ports:
      - "27017:27017"
    volumes:
      - mongo_data:/data/db
    healthcheck:
      test: ["CMD", "mongosh", "--eval", "db.adminCommand('ping')"]
      interval: 10s
      timeout: 5s
      retries: 5

  redis:
    image: redis:7-alpine
    command: redis-server --requirepass ${REDIS_PASSWORD}
    ports:
      - "6379:6379"
    healthcheck:
      test: ["CMD", "redis-cli", "-a", "${REDIS_PASSWORD}", "ping"]
      interval: 5s
      timeout: 3s
      retries: 5

  rabbitmq:
    image: rabbitmq:3.13-management-alpine
    environment:
      RABBITMQ_DEFAULT_USER: ${RABBITMQ_USER}
      RABBITMQ_DEFAULT_PASS: ${RABBITMQ_PASSWORD}
    ports:
      - "5672:5672"
      - "15672:15672"
    healthcheck:
      test: ["CMD", "rabbitmq-diagnostics", "ping"]
      interval: 10s
      timeout: 5s
      retries: 10

volumes:
  postgres_data:
  mongo_data:

secrets:
  pg_password:
    file: ./secrets/pg_password.txt
```

- [ ] **Step 4: Verify infrastructure starts**

```bash
docker compose up -d
docker compose ps
```
Expected: all 4 containers in `healthy` state within 60s.

```bash
docker compose down
```

- [ ] **Step 5: Commit**


---

## Task 3: IdentityService

**Files:**
- Create: `src/Services/IdentityService/Domain/Domain.csproj`
- Create: `src/Services/IdentityService/Domain/Aggregates/User.cs`
- Create: `src/Services/IdentityService/Domain/ValueObjects/Email.cs`
- Create: `src/Services/IdentityService/Domain/Events/UserRegistered.cs`
- Create: `src/Services/IdentityService/Application/Application.csproj`
- Create: `src/Services/IdentityService/Application/Commands/Register/RegisterUserCommand.cs`
- Create: `src/Services/IdentityService/Application/Commands/Register/RegisterUserHandler.cs`
- Create: `src/Services/IdentityService/Application/Commands/Register/RegisterUserValidator.cs`
- Create: `src/Services/IdentityService/Application/Commands/Login/LoginCommand.cs`
- Create: `src/Services/IdentityService/Application/Commands/Login/LoginHandler.cs`
- Create: `src/Services/IdentityService/Application/Abstractions/IUserRepository.cs`
- Create: `src/Services/IdentityService/Application/Abstractions/IPasswordHasher.cs`
- Create: `src/Services/IdentityService/Application/Abstractions/IJwtTokenGenerator.cs`
- Create: `src/Services/IdentityService/Infrastructure/Infrastructure.csproj`
- Create: `src/Services/IdentityService/Infrastructure/Persistence/IdentityDbContext.cs`
- Create: `src/Services/IdentityService/Infrastructure/Persistence/UserRepository.cs`
- Create: `src/Services/IdentityService/Infrastructure/Security/BcryptPasswordHasher.cs`
- Create: `src/Services/IdentityService/Infrastructure/Security/JwtTokenGenerator.cs`
- Create: `src/Services/IdentityService/Infrastructure/Cache/TokenBlacklist.cs`
- Create: `src/Services/IdentityService/Api/Api.csproj`
- Create: `src/Services/IdentityService/Api/Program.cs`
- Create: `src/Services/IdentityService/Api/Controllers/AuthController.cs`
- Create: `src/Services/IdentityService/Api/Dockerfile`
- Create: `tests/IdentityService.Tests/IdentityService.Tests.csproj`
- Create: `tests/IdentityService.Tests/Domain/UserTests.cs`
- Create: `tests/IdentityService.Tests/Application/RegisterUserHandlerTests.cs`

- [ ] **Step 1: Scaffold projects**

```bash
dotnet new classlib -n Domain -o src/Services/IdentityService/Domain --framework net9.0
dotnet new classlib -n Application -o src/Services/IdentityService/Application --framework net9.0
dotnet new classlib -n Infrastructure -o src/Services/IdentityService/Infrastructure --framework net9.0
dotnet new webapi -n Api -o src/Services/IdentityService/Api --framework net9.0 --no-openapi false
dotnet new xunit -n IdentityService.Tests -o tests/IdentityService.Tests --framework net9.0

dotnet sln add src/Services/IdentityService/Domain/Domain.csproj
dotnet sln add src/Services/IdentityService/Application/Application.csproj
dotnet sln add src/Services/IdentityService/Infrastructure/Infrastructure.csproj
dotnet sln add src/Services/IdentityService/Api/Api.csproj
dotnet sln add tests/IdentityService.Tests/IdentityService.Tests.csproj
```

- [ ] **Step 2: Configure project files**

Replace `src/Services/IdentityService/Domain/Domain.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>IdentityService.Domain</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\..\..\SharedKernel\SharedKernel.csproj" />
  </ItemGroup>
</Project>
```

Replace `src/Services/IdentityService/Application/Application.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>IdentityService.Application</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="MediatR" Version="12.4.1" />
    <PackageReference Include="FluentValidation" Version="11.11.0" />
    <ProjectReference Include="..\Domain\Domain.csproj" />
    <ProjectReference Include="..\..\..\..\SharedKernel\SharedKernel.csproj" />
  </ItemGroup>
</Project>
```

Replace `src/Services/IdentityService/Infrastructure/Infrastructure.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>IdentityService.Infrastructure</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="9.0.4" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="9.0.4">
      <PrivateAssets>all</PrivateAssets>
    </PackageReference>
    <PackageReference Include="BCrypt.Net-Next" Version="4.0.3" />
    <PackageReference Include="StackExchange.Redis" Version="2.8.24" />
    <ProjectReference Include="..\Application\Application.csproj" />
  </ItemGroup>
</Project>
```

Replace `src/Services/IdentityService/Api/Api.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>IdentityService.Api</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="MediatR" Version="12.4.1" />
    <PackageReference Include="FluentValidation.AspNetCore" Version="11.3.0" />
    <PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="9.0.4" />
    <PackageReference Include="Serilog.AspNetCore" Version="8.0.3" />
    <PackageReference Include="Serilog.Sinks.Console" Version="6.0.0" />
    <PackageReference Include="Swashbuckle.AspNetCore" Version="7.2.0" />
    <PackageReference Include="AspNetCore.HealthChecks.UI.Client" Version="9.0.0" />
    <PackageReference Include="AspNetCore.HealthChecks.NpgSql" Version="9.0.0" />
    <PackageReference Include="AspNetCore.HealthChecks.Redis" Version="9.0.0" />
    <PackageReference Include="OpenTelemetry.Extensions.Hosting" Version="1.10.0" />
    <PackageReference Include="OpenTelemetry.Instrumentation.AspNetCore" Version="1.10.1" />
    <PackageReference Include="OpenTelemetry.Exporter.Prometheus.AspNetCore" Version="1.10.0-rc.1" />
    <ProjectReference Include="..\Application\Application.csproj" />
    <ProjectReference Include="..\Infrastructure\Infrastructure.csproj" />
  </ItemGroup>
</Project>
```

Replace `tests/IdentityService.Tests/IdentityService.Tests.csproj`:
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
    <ProjectReference Include="..\..\src\Services\IdentityService\Application\Application.csproj" />
    <ProjectReference Include="..\..\src\Services\IdentityService\Domain\Domain.csproj" />
  </ItemGroup>
</Project>
```

- [ ] **Step 3: Write failing domain tests**

Create `tests/IdentityService.Tests/Domain/UserTests.cs`:
```csharp
using FluentAssertions;
using IdentityService.Domain.Aggregates;
using IdentityService.Domain.Events;
using IdentityService.Domain.ValueObjects;
using SharedKernel.Application;

namespace IdentityService.Tests.Domain;

public class UserTests
{
    [Fact]
    public void Register_CreatesUser_AndRaisesUserRegisteredEvent()
    {
        var emailResult = Email.Create("test@example.com");
        var user = User.Register(emailResult.Value, "hashed_pw", "Startup");

        user.Id.Should().NotBeEmpty();
        user.Email.Value.Should().Be("test@example.com");
        user.Role.Should().Be("Startup");
        user.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<UserRegistered>();
    }

    [Fact]
    public void Email_Create_WithInvalidFormat_ReturnsFailure()
    {
        var result = Email.Create("not-an-email");
        result.IsFailure.Should().BeTrue();
    }

    [Fact]
    public void Email_Create_WithEmpty_ReturnsFailure()
    {
        var result = Email.Create("");
        result.IsFailure.Should().BeTrue();
    }

    [Fact]
    public void Email_Create_NormalizesToLowercase()
    {
        var result = Email.Create("Test@Example.COM");
        result.Value.Value.Should().Be("test@example.com");
    }
}
```

- [ ] **Step 4: Run tests — expect FAIL**

```bash
dotnet test tests/IdentityService.Tests -v minimal
```
Expected: build errors — domain types not defined yet.

- [ ] **Step 5: Implement domain**

Create `src/Services/IdentityService/Domain/ValueObjects/Email.cs`:
```csharp
using SharedKernel.Application;
using SharedKernel.Domain;

namespace IdentityService.Domain.ValueObjects;

public sealed record Email : ValueObject
{
    public string Value { get; }
    private Email(string value) => Value = value;

    public static Result<Email> Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Result.Failure<Email>("Email cannot be empty.");
        if (!value.Contains('@') || !value.Contains('.'))
            return Result.Failure<Email>("Email format is invalid.");
        return Result.Success(new Email(value.ToLowerInvariant().Trim()));
    }

    public override string ToString() => Value;
}
```

Create `src/Services/IdentityService/Domain/Events/UserRegistered.cs`:
```csharp
using SharedKernel.Domain;

namespace IdentityService.Domain.Events;

public sealed record UserRegistered(Guid UserId, string Email) : DomainEvent;
```

Create `src/Services/IdentityService/Domain/Aggregates/User.cs`:
```csharp
using IdentityService.Domain.Events;
using IdentityService.Domain.ValueObjects;
using SharedKernel.Domain;

namespace IdentityService.Domain.Aggregates;

public sealed class User : AggregateRoot<Guid>
{
    public Email Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public string Role { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }

    private User() { }

    public static User Register(Email email, string passwordHash, string role)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            PasswordHash = passwordHash,
            Role = role,
            CreatedAt = DateTimeOffset.UtcNow
        };
        user.RaiseDomainEvent(new UserRegistered(user.Id, email.Value));
        return user;
    }

    protected override void Apply(DomainEvent domainEvent) { }
}
```

- [ ] **Step 6: Write failing handler tests**

Create `tests/IdentityService.Tests/Application/RegisterUserHandlerTests.cs`:
```csharp
using FluentAssertions;
using IdentityService.Application.Abstractions;
using IdentityService.Application.Commands.Register;
using IdentityService.Domain.Aggregates;
using NSubstitute;

namespace IdentityService.Tests.Application;

public class RegisterUserHandlerTests
{
    private readonly IUserRepository _repository = Substitute.For<IUserRepository>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();

    [Fact]
    public async Task Handle_ValidCommand_ReturnsSuccessWithUserId()
    {
        _repository.FindByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((User?)null);
        _hasher.Hash("secret123").Returns("hashed_secret");

        var handler = new RegisterUserHandler(_repository, _hasher);
        var result = await handler.Handle(
            new RegisterUserCommand("user@example.com", "secret123"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeEmpty();
        await _repository.Received(1).SaveAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_DuplicateEmail_ReturnsFailure()
    {
        var existing = User.Register(
            IdentityService.Domain.ValueObjects.Email.Create("user@example.com").Value,
            "hash", "Startup");
        _repository.FindByEmailAsync("user@example.com", Arg.Any<CancellationToken>())
            .Returns(existing);

        var handler = new RegisterUserHandler(_repository, _hasher);
        var result = await handler.Handle(
            new RegisterUserCommand("user@example.com", "secret"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Contain("already exists");
    }

    [Fact]
    public async Task Handle_InvalidEmail_ReturnsFailure()
    {
        var handler = new RegisterUserHandler(_repository, _hasher);
        var result = await handler.Handle(
            new RegisterUserCommand("not-an-email", "secret"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        await _repository.DidNotReceive().SaveAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }
}
```

- [ ] **Step 7: Implement application abstractions**

Create `src/Services/IdentityService/Application/Abstractions/IUserRepository.cs`:
```csharp
using IdentityService.Domain.Aggregates;

namespace IdentityService.Application.Abstractions;

public interface IUserRepository
{
    Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task SaveAsync(User user, CancellationToken cancellationToken = default);
}
```

Create `src/Services/IdentityService/Application/Abstractions/IPasswordHasher.cs`:
```csharp
namespace IdentityService.Application.Abstractions;

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}
```

Create `src/Services/IdentityService/Application/Abstractions/IJwtTokenGenerator.cs`:
```csharp
using IdentityService.Domain.Aggregates;

namespace IdentityService.Application.Abstractions;

public interface IJwtTokenGenerator
{
    string Generate(User user);
}
```

- [ ] **Step 8: Implement RegisterUser command**

Create `src/Services/IdentityService/Application/Commands/Register/RegisterUserCommand.cs`:
```csharp
using SharedKernel.Application;

namespace IdentityService.Application.Commands.Register;

public sealed record RegisterUserCommand(
    string Email,
    string Password,
    string Role = "Startup") : ICommand<Guid>;
```

Create `src/Services/IdentityService/Application/Commands/Register/RegisterUserValidator.cs`:
```csharp
using FluentValidation;

namespace IdentityService.Application.Commands.Register;

public sealed class RegisterUserValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        RuleFor(x => x.Role).Must(r => r is "Startup" or "Evaluator" or "Admin")
            .WithMessage("Role must be Startup, Evaluator, or Admin.");
    }
}
```

Create `src/Services/IdentityService/Application/Commands/Register/RegisterUserHandler.cs`:
```csharp
using IdentityService.Application.Abstractions;
using IdentityService.Domain.Aggregates;
using IdentityService.Domain.ValueObjects;
using MediatR;
using SharedKernel.Application;

namespace IdentityService.Application.Commands.Register;

public sealed class RegisterUserHandler(
    IUserRepository repository,
    IPasswordHasher passwordHasher) : IRequestHandler<RegisterUserCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        var emailResult = Email.Create(request.Email);
        if (emailResult.IsFailure)
            return Result.Failure<Guid>(emailResult.Error);

        var existing = await repository.FindByEmailAsync(emailResult.Value.Value, cancellationToken);
        if (existing is not null)
            return Result.Failure<Guid>("A user with this email already exists.");

        var hash = passwordHasher.Hash(request.Password);
        var user = User.Register(emailResult.Value, hash, request.Role);

        await repository.SaveAsync(user, cancellationToken);
        return Result.Success(user.Id);
    }
}
```

- [ ] **Step 9: Implement Login command**

Create `src/Services/IdentityService/Application/Commands/Login/LoginCommand.cs`:
```csharp
using SharedKernel.Application;

namespace IdentityService.Application.Commands.Login;

public sealed record LoginCommand(string Email, string Password) : ICommand<string>;
```

Create `src/Services/IdentityService/Application/Commands/Login/LoginHandler.cs`:
```csharp
using IdentityService.Application.Abstractions;
using MediatR;
using SharedKernel.Application;

namespace IdentityService.Application.Commands.Login;

public sealed class LoginHandler(
    IUserRepository repository,
    IPasswordHasher passwordHasher,
    IJwtTokenGenerator tokenGenerator) : IRequestHandler<LoginCommand, Result<string>>
{
    public async Task<Result<string>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await repository.FindByEmailAsync(request.Email.ToLowerInvariant(), cancellationToken);
        if (user is null || !passwordHasher.Verify(request.Password, user.PasswordHash))
            return Result.Failure<string>("Invalid credentials.");

        var token = tokenGenerator.Generate(user);
        return Result.Success(token);
    }
}
```

- [ ] **Step 10: Run tests — expect PASS**

```bash
dotnet test tests/IdentityService.Tests -v minimal
```
Expected: `7 passed, 0 failed`

- [ ] **Step 11: Implement Infrastructure**

Create `src/Services/IdentityService/Infrastructure/Persistence/IdentityDbContext.cs`:
```csharp
using IdentityService.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Infrastructure.Persistence;

public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(b =>
        {
            b.ToTable("users");
            b.HasKey(u => u.Id);
            b.Property(u => u.Id).ValueGeneratedNever();
            b.OwnsOne(u => u.Email, e => e.Property(v => v.Value)
                .HasColumnName("email").HasMaxLength(320).IsRequired());
            b.Property(u => u.PasswordHash).HasColumnName("password_hash").IsRequired();
            b.Property(u => u.Role).HasColumnName("role").HasMaxLength(50).IsRequired();
            b.Property(u => u.CreatedAt).HasColumnName("created_at");
            b.HasIndex("email").IsUnique();
            b.Ignore(u => u.DomainEvents);
            b.Ignore(u => u.Version);
        });
    }
}
```

Create `src/Services/IdentityService/Infrastructure/Persistence/UserRepository.cs`:
```csharp
using IdentityService.Application.Abstractions;
using IdentityService.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Infrastructure.Persistence;

public sealed class UserRepository(IdentityDbContext context) : IUserRepository
{
    public async Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        await context.Users.FirstOrDefaultAsync(u => u.Email.Value == email, cancellationToken);

    public async Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await context.Users.FindAsync([id], cancellationToken);

    public async Task SaveAsync(User user, CancellationToken cancellationToken = default)
    {
        var entry = context.Entry(user);
        if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            context.Users.Add(user);
        await context.SaveChangesAsync(cancellationToken);
        user.ClearDomainEvents();
    }
}
```

Create `src/Services/IdentityService/Infrastructure/Security/BcryptPasswordHasher.cs`:
```csharp
using IdentityService.Application.Abstractions;

namespace IdentityService.Infrastructure.Security;

public sealed class BcryptPasswordHasher : IPasswordHasher
{
    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, workFactor: 12);
    public bool Verify(string password, string hash) => BCrypt.Net.BCrypt.Verify(password, hash);
}
```

Create `src/Services/IdentityService/Infrastructure/Security/JwtTokenGenerator.cs`:
```csharp
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using IdentityService.Application.Abstractions;
using IdentityService.Domain.Aggregates;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace IdentityService.Infrastructure.Security;

public sealed class JwtTokenGenerator(IConfiguration configuration) : IJwtTokenGenerator
{
    public string Generate(User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:Secret"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email.Value),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"],
            audience: configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
```

Create `src/Services/IdentityService/Infrastructure/Cache/TokenBlacklist.cs`:
```csharp
using StackExchange.Redis;

namespace IdentityService.Infrastructure.Cache;

public sealed class TokenBlacklist(IConnectionMultiplexer redis)
{
    private readonly IDatabase _db = redis.GetDatabase();

    public async Task RevokeAsync(string jti, TimeSpan expiresIn) =>
        await _db.StringSetAsync($"token:blacklist:{jti}", "1", expiresIn);

    public async Task<bool> IsRevokedAsync(string jti) =>
        await _db.KeyExistsAsync($"token:blacklist:{jti}");
}
```

- [ ] **Step 12: Implement API**

Create `src/Services/IdentityService/Api/Controllers/AuthController.cs`:
```csharp
using IdentityService.Application.Commands.Login;
using IdentityService.Application.Commands.Register;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace IdentityService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController(ISender sender) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register(RegisterUserCommand command, CancellationToken ct)
    {
        var result = await sender.Send(command, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Register), new { id = result.Value }, result.Value)
            : BadRequest(result.Error);
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginCommand command, CancellationToken ct)
    {
        var result = await sender.Send(command, ct);
        return result.IsSuccess
            ? Ok(new { token = result.Value })
            : Unauthorized(result.Error);
    }
}
```

Create `src/Services/IdentityService/Api/Program.cs`:
```csharp
using System.Text;
using FluentValidation;
using IdentityService.Application.Abstractions;
using IdentityService.Application.Commands.Register;
using IdentityService.Infrastructure.Cache;
using IdentityService.Infrastructure.Persistence;
using IdentityService.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Formatting.Json;
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(new JsonFormatter())
    .CreateBootstrapLogger();

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) =>
    cfg.ReadFrom.Configuration(ctx.Configuration)
       .Enrich.FromLogContext()
       .Enrich.WithProperty("Service", "IdentityService")
       .WriteTo.Console(new JsonFormatter()));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(RegisterUserCommand).Assembly));

builder.Services.AddValidatorsFromAssembly(typeof(RegisterUserCommand).Assembly);

builder.Services.AddDbContext<IdentityDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Database")));

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IPasswordHasher, BcryptPasswordHasher>();
builder.Services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
builder.Services.AddSingleton<TokenBlacklist>();

builder.Services.AddSingleton<StackExchange.Redis.IConnectionMultiplexer>(_ =>
    StackExchange.Redis.ConnectionMultiplexer.Connect(
        builder.Configuration.GetConnectionString("Redis")!));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Secret"]!))
        };
    });

builder.Services.AddAuthorization();

builder.Services
    .AddHealthChecks()
    .AddNpgsql(builder.Configuration.GetConnectionString("Database")!, name: "postgres", tags: ["ready"])
    .AddRedis(builder.Configuration.GetConnectionString("Redis")!, name: "redis", tags: ["ready"]);

var app = builder.Build();

app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.Use(async (ctx, next) =>
{
    var correlationId = ctx.Request.Headers["X-Correlation-ID"].FirstOrDefault()
        ?? Guid.NewGuid().ToString();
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
{
    var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
    await db.Database.MigrateAsync();
}

app.Run();
```

Create `src/Services/IdentityService/Api/appsettings.json`:
```json
{
  "ConnectionStrings": {
    "Database": "Host=localhost;Port=5432;Database=identity_db;Username=ApplyCore;Password=dev_password_change_me",
    "Redis": "localhost:6379,password=dev_redis_pw"
  },
  "Jwt": {
    "Secret": "dev-jwt-secret-at-least-32-chars-long!!",
    "Issuer": "ApplyCore",
    "Audience": "ApplyCore-clients"
  },
  "Serilog": {
    "MinimumLevel": { "Default": "Information" }
  }
}
```

- [ ] **Step 13: Add EF migration**

```bash
dotnet ef migrations add Initial \
  --project src/Services/IdentityService/Infrastructure \
  --startup-project src/Services/IdentityService/Api \
  --output-dir Persistence/Migrations
```

- [ ] **Step 14: Create Dockerfile**

Create `src/Services/IdentityService/Api/Dockerfile`:
```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["Services/IdentityService/Api/Api.csproj", "Services/IdentityService/Api/"]
COPY ["Services/IdentityService/Application/Application.csproj", "Services/IdentityService/Application/"]
COPY ["Services/IdentityService/Domain/Domain.csproj", "Services/IdentityService/Domain/"]
COPY ["Services/IdentityService/Infrastructure/Infrastructure.csproj", "Services/IdentityService/Infrastructure/"]
COPY ["SharedKernel/SharedKernel.csproj", "SharedKernel/"]
RUN dotnet restore "Services/IdentityService/Api/Api.csproj"
COPY . .
RUN dotnet publish "Services/IdentityService/Api/Api.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
USER appuser
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Api.dll"]
```

- [ ] **Step 15: Add identity-service to docker-compose.yml**

Add this service block to `docker-compose.yml` under `services:`:
```yaml
  identity-service:
    build:
      context: ./src
      dockerfile: Services/IdentityService/Api/Dockerfile
    ports:
      - "5001:8080"
    environment:
      - ConnectionStrings__Database=Host=postgres;Port=5432;Database=identity_db;Username=ApplyCore;Password=${POSTGRES_PASSWORD}
      - ConnectionStrings__Redis=redis:6379,password=${REDIS_PASSWORD}
      - Jwt__Secret=${JWT_SECRET}
      - Jwt__Issuer=ApplyCore
      - Jwt__Audience=ApplyCore-clients
      - ASPNETCORE_ENVIRONMENT=Development
    depends_on:
      postgres: { condition: service_healthy }
      redis: { condition: service_healthy }
```

- [ ] **Step 16: Smoke test the service**

```bash
docker compose up postgres redis -d
dotnet run --project src/Services/IdentityService/Api
```

In a separate terminal:
```bash
curl -X POST http://localhost:5001/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"email":"admin@test.com","password":"Password123!","role":"Admin"}'
# Expected: 201 Created with a Guid

curl -X POST http://localhost:5001/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"admin@test.com","password":"Password123!"}'
# Expected: 200 OK with {"token": "eyJ..."}
```

- [ ] **Step 17: Commit**


---

## Task 4: ApiGateway (Ocelot)

**Files:**
- Create: `src/ApiGateway/ApiGateway.csproj`
- Create: `src/ApiGateway/Program.cs`
- Create: `src/ApiGateway/ocelot.json`
- Create: `src/ApiGateway/ocelot.k8s.json`
- Create: `src/ApiGateway/Dockerfile`

- [ ] **Step 1: Scaffold project**

```bash
dotnet new webapi -n ApiGateway -o src/ApiGateway --framework net9.0
dotnet sln add src/ApiGateway/ApiGateway.csproj
```

Replace `src/ApiGateway/ApiGateway.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>ApiGateway</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Ocelot" Version="23.4.2" />
    <PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="9.0.4" />
    <PackageReference Include="Serilog.AspNetCore" Version="8.0.3" />
    <PackageReference Include="Serilog.Sinks.Console" Version="6.0.0" />
  </ItemGroup>
</Project>
```

- [ ] **Step 2: Create ocelot.json (docker-compose routes)**

Create `src/ApiGateway/ocelot.json`:
```json
{
  "Routes": [
    {
      "DownstreamPathTemplate": "/api/{everything}",
      "DownstreamScheme": "http",
      "DownstreamHostAndPorts": [{ "Host": "identity-service", "Port": 8080 }],
      "UpstreamPathTemplate": "/gateway/identity/{everything}",
      "UpstreamHttpMethod": ["GET", "POST", "PUT", "DELETE"],
      "AuthenticationOptions": { "AuthenticationProviderKey": "" }
    },
    {
      "DownstreamPathTemplate": "/api/{everything}",
      "DownstreamScheme": "http",
      "DownstreamHostAndPorts": [{ "Host": "startup-registry-service", "Port": 8080 }],
      "UpstreamPathTemplate": "/gateway/startups/{everything}",
      "UpstreamHttpMethod": ["GET", "POST", "PUT"],
      "AuthenticationOptions": { "AuthenticationProviderKey": "Bearer" }
    },
    {
      "DownstreamPathTemplate": "/api/{everything}",
      "DownstreamScheme": "http",
      "DownstreamHostAndPorts": [{ "Host": "incentive-program-service", "Port": 8080 }],
      "UpstreamPathTemplate": "/gateway/programs/{everything}",
      "UpstreamHttpMethod": ["GET", "POST", "PUT"],
      "AuthenticationOptions": { "AuthenticationProviderKey": "Bearer" }
    },
    {
      "DownstreamPathTemplate": "/api/{everything}",
      "DownstreamScheme": "http",
      "DownstreamHostAndPorts": [{ "Host": "application-service", "Port": 8080 }],
      "UpstreamPathTemplate": "/gateway/applications/{everything}",
      "UpstreamHttpMethod": ["GET", "POST", "PUT"],
      "AuthenticationOptions": { "AuthenticationProviderKey": "Bearer" }
    },
    {
      "DownstreamPathTemplate": "/api/{everything}",
      "DownstreamScheme": "http",
      "DownstreamHostAndPorts": [{ "Host": "evaluation-service", "Port": 8080 }],
      "UpstreamPathTemplate": "/gateway/evaluations/{everything}",
      "UpstreamHttpMethod": ["GET", "POST"],
      "AuthenticationOptions": { "AuthenticationProviderKey": "Bearer" }
    },
    {
      "DownstreamPathTemplate": "/api/{everything}",
      "DownstreamScheme": "http",
      "DownstreamHostAndPorts": [{ "Host": "disbursement-service", "Port": 8080 }],
      "UpstreamPathTemplate": "/gateway/disbursements/{everything}",
      "UpstreamHttpMethod": ["GET"],
      "AuthenticationOptions": { "AuthenticationProviderKey": "Bearer" }
    }
  ],
  "GlobalConfiguration": {
    "BaseUrl": "http://localhost:5000"
  }
}
```

- [ ] **Step 3: Create Program.cs**

Create `src/ApiGateway/Program.cs`:
```csharp
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using Serilog;
using Serilog.Formatting.Json;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(new JsonFormatter())
    .CreateBootstrapLogger();

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) =>
    cfg.ReadFrom.Configuration(ctx.Configuration)
       .Enrich.FromLogContext()
       .Enrich.WithProperty("Service", "ApiGateway")
       .WriteTo.Console(new JsonFormatter()));

builder.Configuration.AddJsonFile("ocelot.json", optional: false, reloadOnChange: true);

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer("Bearer", opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Secret"]!))
        };
    });

builder.Services.AddOcelot();

var app = builder.Build();

app.Use(async (ctx, next) =>
{
    var correlationId = ctx.Request.Headers["X-Correlation-ID"].FirstOrDefault()
        ?? Guid.NewGuid().ToString();
    ctx.Response.Headers["X-Correlation-ID"] = correlationId;
    using (Serilog.Context.LogContext.PushProperty("CorrelationId", correlationId))
        await next();
});

app.UseAuthentication();
app.UseAuthorization();
await app.UseOcelot();
app.Run();
```

Create `src/ApiGateway/appsettings.json`:
```json
{
  "Jwt": {
    "Secret": "dev-jwt-secret-at-least-32-chars-long!!",
    "Issuer": "ApplyCore",
    "Audience": "ApplyCore-clients"
  },
  "Serilog": {
    "MinimumLevel": { "Default": "Information" }
  }
}
```

- [ ] **Step 4: Create Dockerfile**

Create `src/ApiGateway/Dockerfile`:
```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["ApiGateway/ApiGateway.csproj", "ApiGateway/"]
RUN dotnet restore "ApiGateway/ApiGateway.csproj"
COPY . .
RUN dotnet publish "ApiGateway/ApiGateway.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
USER appuser
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ApiGateway.dll"]
```

- [ ] **Step 5: Add api-gateway to docker-compose.yml**

Add under `services:`:
```yaml
  api-gateway:
    build:
      context: ./src
      dockerfile: ApiGateway/Dockerfile
    ports:
      - "5000:8080"
    environment:
      - Jwt__Secret=${JWT_SECRET}
      - Jwt__Issuer=ApplyCore
      - Jwt__Audience=ApplyCore-clients
    depends_on:
      - identity-service
```

- [ ] **Step 6: Build and verify**

```bash
dotnet build src/ApiGateway/ApiGateway.csproj
```
Expected: Build succeeded with 0 errors.

- [ ] **Step 7: Commit**


