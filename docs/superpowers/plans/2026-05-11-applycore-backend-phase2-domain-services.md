# ApplyCore Backend — Phase 2: Domain Services

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Implement StartupRegistryService, IncentiveProgramService, ApplicationService (with Event Sourcing), and EvaluationService. Each service follows the Vertical Slice architecture with DDD aggregates, CQRS via MediatR, EF Core read models, and MassTransit event publishing.

**Architecture:** Services communicate via integration events over RabbitMQ (local) / Azure Service Bus (cloud). ApplicationService introduces Event Sourcing: domain events written to MongoDB, read model projected to PostgreSQL. All services share the SharedKernel DDD primitives from Phase 1.

**Prerequisites:** Phase 1 complete (SharedKernel, docker-compose, IdentityService, ApiGateway).

**Tech Stack:** .NET 9, MediatR 12, EF Core 9 + Npgsql, MongoDB.Driver 3.x, MassTransit 8 + RabbitMQ (local), StackExchange.Redis, FluentValidation, xUnit, FluentAssertions, NSubstitute

---

## Task 5: StartupRegistryService

**Files:**
- Create: `src/Services/StartupRegistryService/Domain/Domain.csproj`
- Create: `src/Services/StartupRegistryService/Domain/Aggregates/Startup.cs`
- Create: `src/Services/StartupRegistryService/Domain/ValueObjects/VatNumber.cs`
- Create: `src/Services/StartupRegistryService/Domain/ValueObjects/StartupStatus.cs`
- Create: `src/Services/StartupRegistryService/Domain/Events/StartupRegistered.cs`
- Create: `src/Services/StartupRegistryService/Application/Application.csproj`
- Create: `src/Services/StartupRegistryService/Application/Abstractions/IStartupRepository.cs`
- Create: `src/Services/StartupRegistryService/Application/Abstractions/IStartupCache.cs`
- Create: `src/Services/StartupRegistryService/Application/Commands/RegisterStartup/RegisterStartupCommand.cs`
- Create: `src/Services/StartupRegistryService/Application/Commands/RegisterStartup/RegisterStartupHandler.cs`
- Create: `src/Services/StartupRegistryService/Application/Commands/RegisterStartup/RegisterStartupValidator.cs`
- Create: `src/Services/StartupRegistryService/Application/Queries/GetStartup/GetStartupQuery.cs`
- Create: `src/Services/StartupRegistryService/Application/Queries/GetStartup/GetStartupHandler.cs`
- Create: `src/Services/StartupRegistryService/Application/Queries/GetStartup/StartupDto.cs`
- Create: `src/Services/StartupRegistryService/Contracts/Contracts.csproj`
- Create: `src/Services/StartupRegistryService/Contracts/IntegrationEvents.cs`
- Create: `src/Services/StartupRegistryService/Infrastructure/Infrastructure.csproj`
- Create: `src/Services/StartupRegistryService/Infrastructure/Persistence/StartupDbContext.cs`
- Create: `src/Services/StartupRegistryService/Infrastructure/Persistence/StartupRepository.cs`
- Create: `src/Services/StartupRegistryService/Infrastructure/Cache/StartupCache.cs`
- Create: `src/Services/StartupRegistryService/Infrastructure/Messaging/StartupEventPublisher.cs`
- Create: `src/Services/StartupRegistryService/Api/Api.csproj`
- Create: `src/Services/StartupRegistryService/Api/Program.cs`
- Create: `src/Services/StartupRegistryService/Api/Controllers/StartupsController.cs`
- Create: `src/Services/StartupRegistryService/Api/Dockerfile`
- Create: `src/Services/StartupRegistryService/Api/appsettings.json`
- Create: `tests/StartupRegistryService.Tests/StartupRegistryService.Tests.csproj`
- Create: `tests/StartupRegistryService.Tests/Domain/StartupTests.cs`
- Create: `tests/StartupRegistryService.Tests/Application/RegisterStartupHandlerTests.cs`

- [ ] **Step 1: Scaffold projects**

```bash
dotnet new classlib -n Domain -o src/Services/StartupRegistryService/Domain --framework net9.0
dotnet new classlib -n Application -o src/Services/StartupRegistryService/Application --framework net9.0
dotnet new classlib -n Contracts -o src/Services/StartupRegistryService/Contracts --framework net9.0
dotnet new classlib -n Infrastructure -o src/Services/StartupRegistryService/Infrastructure --framework net9.0
dotnet new webapi -n Api -o src/Services/StartupRegistryService/Api --framework net9.0
dotnet new xunit -n StartupRegistryService.Tests -o tests/StartupRegistryService.Tests --framework net9.0

dotnet sln add src/Services/StartupRegistryService/Domain/Domain.csproj
dotnet sln add src/Services/StartupRegistryService/Application/Application.csproj
dotnet sln add src/Services/StartupRegistryService/Contracts/Contracts.csproj
dotnet sln add src/Services/StartupRegistryService/Infrastructure/Infrastructure.csproj
dotnet sln add src/Services/StartupRegistryService/Api/Api.csproj
dotnet sln add tests/StartupRegistryService.Tests/StartupRegistryService.Tests.csproj
```

- [ ] **Step 2: Configure project files**

`src/Services/StartupRegistryService/Domain/Domain.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>StartupRegistryService.Domain</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\..\..\SharedKernel\SharedKernel.csproj" />
  </ItemGroup>
</Project>
```

`src/Services/StartupRegistryService/Application/Application.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>StartupRegistryService.Application</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="MediatR" Version="12.4.1" />
    <PackageReference Include="FluentValidation" Version="11.11.0" />
    <ProjectReference Include="..\Domain\Domain.csproj" />
    <ProjectReference Include="..\Contracts\Contracts.csproj" />
    <ProjectReference Include="..\..\..\..\SharedKernel\SharedKernel.csproj" />
  </ItemGroup>
</Project>
```

`src/Services/StartupRegistryService/Contracts/Contracts.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>StartupRegistryService.Contracts</RootNamespace>
  </PropertyGroup>
</Project>
```

`src/Services/StartupRegistryService/Infrastructure/Infrastructure.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>StartupRegistryService.Infrastructure</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="9.0.4" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="9.0.4">
      <PrivateAssets>all</PrivateAssets>
    </PackageReference>
    <PackageReference Include="StackExchange.Redis" Version="2.8.24" />
    <PackageReference Include="MassTransit.RabbitMQ" Version="8.3.6" />
    <ProjectReference Include="..\Application\Application.csproj" />
  </ItemGroup>
</Project>
```

`src/Services/StartupRegistryService/Api/Api.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>StartupRegistryService.Api</RootNamespace>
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
    <ProjectReference Include="..\Application\Application.csproj" />
    <ProjectReference Include="..\Infrastructure\Infrastructure.csproj" />
  </ItemGroup>
</Project>
```

`tests/StartupRegistryService.Tests/StartupRegistryService.Tests.csproj`:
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
    <ProjectReference Include="..\..\src\Services\StartupRegistryService\Application\Application.csproj" />
    <ProjectReference Include="..\..\src\Services\StartupRegistryService\Domain\Domain.csproj" />
  </ItemGroup>
</Project>
```

- [ ] **Step 3: Write failing domain tests**

Create `tests/StartupRegistryService.Tests/Domain/StartupTests.cs`:
```csharp
using FluentAssertions;
using SharedKernel.Application;
using StartupRegistryService.Domain.Aggregates;
using StartupRegistryService.Domain.Events;
using StartupRegistryService.Domain.ValueObjects;

namespace StartupRegistryService.Tests.Domain;

public class StartupTests
{
    [Fact]
    public void Register_CreatesStartup_WithActiveStatus_AndRaisesEvent()
    {
        var vatResult = VatNumber.Create("IT12345678901");
        var startup = Startup.Register("Acme Corp", vatResult.Value, DateOnly.Parse("2024-01-15"));

        startup.LegalName.Should().Be("Acme Corp");
        startup.Status.Should().Be(StartupStatus.Active);
        startup.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<StartupRegistered>();
    }

    [Fact]
    public void VatNumber_Create_WithValidFormat_Succeeds()
    {
        var result = VatNumber.Create("IT12345678901");
        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("IT12345678901");
    }

    [Fact]
    public void VatNumber_Create_WithEmpty_Fails()
    {
        var result = VatNumber.Create("");
        result.IsFailure.Should().BeTrue();
    }

    [Fact]
    public void Suspend_ChangesStatusToSuspended()
    {
        var startup = Startup.Register("Acme Corp",
            VatNumber.Create("IT12345678901").Value, DateOnly.Parse("2024-01-15"));
        startup.Suspend();
        startup.Status.Should().Be(StartupStatus.Suspended);
    }
}
```

- [ ] **Step 4: Run tests — expect FAIL**

```bash
dotnet test tests/StartupRegistryService.Tests -v minimal
```
Expected: build errors — domain types not yet defined.

- [ ] **Step 5: Implement domain**

Create `src/Services/StartupRegistryService/Domain/ValueObjects/StartupStatus.cs`:
```csharp
namespace StartupRegistryService.Domain.ValueObjects;

public enum StartupStatus { Active, Suspended, Dissolved }
```

Create `src/Services/StartupRegistryService/Domain/ValueObjects/VatNumber.cs`:
```csharp
using SharedKernel.Application;
using SharedKernel.Domain;

namespace StartupRegistryService.Domain.ValueObjects;

public sealed record VatNumber : ValueObject
{
    public string Value { get; }
    private VatNumber(string value) => Value = value;

    public static Result<VatNumber> Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Result.Failure<VatNumber>("VAT number cannot be empty.");
        var trimmed = value.Trim().ToUpperInvariant();
        if (trimmed.Length < 5 || trimmed.Length > 15)
            return Result.Failure<VatNumber>("VAT number must be between 5 and 15 characters.");
        return Result.Success(new VatNumber(trimmed));
    }

    public override string ToString() => Value;
}
```

Create `src/Services/StartupRegistryService/Domain/Events/StartupRegistered.cs`:
```csharp
using SharedKernel.Domain;

namespace StartupRegistryService.Domain.Events;

public sealed record StartupRegistered(Guid StartupId, string LegalName, string VatNumber) : DomainEvent;
```

Create `src/Services/StartupRegistryService/Domain/Aggregates/Startup.cs`:
```csharp
using SharedKernel.Domain;
using StartupRegistryService.Domain.Events;
using StartupRegistryService.Domain.ValueObjects;

namespace StartupRegistryService.Domain.Aggregates;

public sealed class Startup : AggregateRoot<Guid>
{
    public string LegalName { get; private set; } = null!;
    public VatNumber VatNumber { get; private set; } = null!;
    public DateOnly IncorporationDate { get; private set; }
    public StartupStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private Startup() { }

    public static Startup Register(string legalName, VatNumber vatNumber, DateOnly incorporationDate)
    {
        var startup = new Startup
        {
            Id = Guid.NewGuid(),
            LegalName = legalName,
            VatNumber = vatNumber,
            IncorporationDate = incorporationDate,
            Status = StartupStatus.Active,
            CreatedAt = DateTimeOffset.UtcNow
        };
        startup.RaiseDomainEvent(new StartupRegistered(startup.Id, legalName, vatNumber.Value));
        return startup;
    }

    public void Suspend()
    {
        Status = StartupStatus.Suspended;
    }

    protected override void Apply(DomainEvent domainEvent) { }
}
```

- [ ] **Step 6: Implement integration event contract**

Create `src/Services/StartupRegistryService/Contracts/IntegrationEvents.cs`:
```csharp
namespace StartupRegistryService.Contracts;

public sealed record StartupRegisteredIntegrationEvent(
    Guid StartupId,
    string LegalName,
    string VatNumber,
    DateTimeOffset RegisteredAt);
```

- [ ] **Step 7: Implement application layer**

Create `src/Services/StartupRegistryService/Application/Abstractions/IStartupRepository.cs`:
```csharp
using StartupRegistryService.Domain.Aggregates;

namespace StartupRegistryService.Application.Abstractions;

public interface IStartupRepository
{
    Task<Startup?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsByVatNumberAsync(string vatNumber, CancellationToken cancellationToken = default);
    Task SaveAsync(Startup startup, CancellationToken cancellationToken = default);
}
```

Create `src/Services/StartupRegistryService/Application/Abstractions/IStartupCache.cs`:
```csharp
using StartupRegistryService.Application.Queries.GetStartup;

namespace StartupRegistryService.Application.Abstractions;

public interface IStartupCache
{
    Task<StartupDto?> GetAsync(Guid startupId, CancellationToken cancellationToken = default);
    Task SetAsync(StartupDto dto, CancellationToken cancellationToken = default);
    Task InvalidateAsync(Guid startupId, CancellationToken cancellationToken = default);
}
```

Create `src/Services/StartupRegistryService/Application/Queries/GetStartup/StartupDto.cs`:
```csharp
namespace StartupRegistryService.Application.Queries.GetStartup;

public sealed record StartupDto(
    Guid Id,
    string LegalName,
    string VatNumber,
    DateOnly IncorporationDate,
    string Status,
    DateTimeOffset CreatedAt);
```

Create `src/Services/StartupRegistryService/Application/Queries/GetStartup/GetStartupQuery.cs`:
```csharp
using SharedKernel.Application;

namespace StartupRegistryService.Application.Queries.GetStartup;

public sealed record GetStartupQuery(Guid StartupId) : IQuery<StartupDto>;
```

Create `src/Services/StartupRegistryService/Application/Queries/GetStartup/GetStartupHandler.cs`:
```csharp
using MediatR;
using SharedKernel.Application;
using StartupRegistryService.Application.Abstractions;

namespace StartupRegistryService.Application.Queries.GetStartup;

public sealed class GetStartupHandler(
    IStartupRepository repository,
    IStartupCache cache) : IRequestHandler<GetStartupQuery, Result<StartupDto>>
{
    public async Task<Result<StartupDto>> Handle(GetStartupQuery request, CancellationToken cancellationToken)
    {
        var cached = await cache.GetAsync(request.StartupId, cancellationToken);
        if (cached is not null)
            return Result.Success(cached);

        var startup = await repository.FindByIdAsync(request.StartupId, cancellationToken);
        if (startup is null)
            return Result.Failure<StartupDto>($"Startup {request.StartupId} not found.");

        var dto = new StartupDto(startup.Id, startup.LegalName, startup.VatNumber.Value,
            startup.IncorporationDate, startup.Status.ToString(), startup.CreatedAt);

        await cache.SetAsync(dto, cancellationToken);
        return Result.Success(dto);
    }
}
```

Create `src/Services/StartupRegistryService/Application/Commands/RegisterStartup/RegisterStartupCommand.cs`:
```csharp
using SharedKernel.Application;

namespace StartupRegistryService.Application.Commands.RegisterStartup;

public sealed record RegisterStartupCommand(
    string LegalName,
    string VatNumber,
    DateOnly IncorporationDate) : ICommand<Guid>;
```

Create `src/Services/StartupRegistryService/Application/Commands/RegisterStartup/RegisterStartupValidator.cs`:
```csharp
using FluentValidation;

namespace StartupRegistryService.Application.Commands.RegisterStartup;

public sealed class RegisterStartupValidator : AbstractValidator<RegisterStartupCommand>
{
    public RegisterStartupValidator()
    {
        RuleFor(x => x.LegalName).NotEmpty().MaximumLength(255);
        RuleFor(x => x.VatNumber).NotEmpty().MinimumLength(5).MaximumLength(15);
        RuleFor(x => x.IncorporationDate).LessThanOrEqualTo(DateOnly.FromDateTime(DateTime.UtcNow));
    }
}
```

Create `src/Services/StartupRegistryService/Application/Commands/RegisterStartup/RegisterStartupHandler.cs`:
```csharp
using MassTransit;
using MediatR;
using SharedKernel.Application;
using StartupRegistryService.Application.Abstractions;
using StartupRegistryService.Contracts;
using StartupRegistryService.Domain.Aggregates;
using StartupRegistryService.Domain.ValueObjects;

namespace StartupRegistryService.Application.Commands.RegisterStartup;

public sealed class RegisterStartupHandler(
    IStartupRepository repository,
    IPublishEndpoint publisher) : IRequestHandler<RegisterStartupCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(RegisterStartupCommand request, CancellationToken cancellationToken)
    {
        var vatResult = VatNumber.Create(request.VatNumber);
        if (vatResult.IsFailure)
            return Result.Failure<Guid>(vatResult.Error);

        var exists = await repository.ExistsByVatNumberAsync(vatResult.Value.Value, cancellationToken);
        if (exists)
            return Result.Failure<Guid>("A startup with this VAT number already exists.");

        var startup = Startup.Register(request.LegalName, vatResult.Value, request.IncorporationDate);
        await repository.SaveAsync(startup, cancellationToken);

        await publisher.Publish(new StartupRegisteredIntegrationEvent(
            startup.Id, startup.LegalName, startup.VatNumber.Value, startup.CreatedAt),
            cancellationToken);

        return Result.Success(startup.Id);
    }
}
```

- [ ] **Step 8: Write failing handler tests**

Create `tests/StartupRegistryService.Tests/Application/RegisterStartupHandlerTests.cs`:
```csharp
using FluentAssertions;
using MassTransit;
using NSubstitute;
using SharedKernel.Application;
using StartupRegistryService.Application.Abstractions;
using StartupRegistryService.Application.Commands.RegisterStartup;
using StartupRegistryService.Contracts;
using StartupRegistryService.Domain.Aggregates;

namespace StartupRegistryService.Tests.Application;

public class RegisterStartupHandlerTests
{
    private readonly IStartupRepository _repository = Substitute.For<IStartupRepository>();
    private readonly IPublishEndpoint _publisher = Substitute.For<IPublishEndpoint>();

    [Fact]
    public async Task Handle_ValidCommand_PersistsAndPublishesEvent()
    {
        _repository.ExistsByVatNumberAsync("IT12345678901", Arg.Any<CancellationToken>()).Returns(false);

        var handler = new RegisterStartupHandler(_repository, _publisher);
        var result = await handler.Handle(
            new RegisterStartupCommand("Acme Corp", "IT12345678901", DateOnly.Parse("2024-01-15")),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeEmpty();
        await _repository.Received(1).SaveAsync(Arg.Any<Startup>(), Arg.Any<CancellationToken>());
        await _publisher.Received(1).Publish(Arg.Any<StartupRegisteredIntegrationEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_DuplicateVatNumber_ReturnsFailure()
    {
        _repository.ExistsByVatNumberAsync("IT12345678901", Arg.Any<CancellationToken>()).Returns(true);

        var handler = new RegisterStartupHandler(_repository, _publisher);
        var result = await handler.Handle(
            new RegisterStartupCommand("Acme Corp", "IT12345678901", DateOnly.Parse("2024-01-15")),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Contain("already exists");
        await _repository.DidNotReceive().SaveAsync(Arg.Any<Startup>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_InvalidVatNumber_ReturnsFailure()
    {
        var handler = new RegisterStartupHandler(_repository, _publisher);
        var result = await handler.Handle(
            new RegisterStartupCommand("Acme", "", DateOnly.Parse("2024-01-15")),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
    }
}
```

- [ ] **Step 9: Run tests — expect PASS**

```bash
dotnet test tests/StartupRegistryService.Tests -v minimal
```
Expected: `7 passed, 0 failed`

- [ ] **Step 10: Implement infrastructure**

Create `src/Services/StartupRegistryService/Infrastructure/Persistence/StartupDbContext.cs`:
```csharp
using Microsoft.EntityFrameworkCore;
using StartupRegistryService.Domain.Aggregates;
using StartupRegistryService.Domain.ValueObjects;

namespace StartupRegistryService.Infrastructure.Persistence;

public sealed class StartupDbContext(DbContextOptions<StartupDbContext> options) : DbContext(options)
{
    public DbSet<Startup> Startups => Set<Startup>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Startup>(b =>
        {
            b.ToTable("startups");
            b.HasKey(s => s.Id);
            b.Property(s => s.Id).ValueGeneratedNever();
            b.Property(s => s.LegalName).HasColumnName("legal_name").HasMaxLength(255).IsRequired();
            b.OwnsOne(s => s.VatNumber, v =>
                v.Property(x => x.Value).HasColumnName("vat_number").HasMaxLength(15).IsRequired());
            b.Property(s => s.IncorporationDate).HasColumnName("incorporation_date");
            b.Property(s => s.Status).HasColumnName("status")
                .HasConversion<string>().HasMaxLength(50);
            b.Property(s => s.CreatedAt).HasColumnName("created_at");
            b.HasIndex("vat_number").IsUnique();
            b.Ignore(s => s.DomainEvents);
            b.Ignore(s => s.Version);
        });
    }
}
```

Create `src/Services/StartupRegistryService/Infrastructure/Persistence/StartupRepository.cs`:
```csharp
using Microsoft.EntityFrameworkCore;
using StartupRegistryService.Application.Abstractions;
using StartupRegistryService.Domain.Aggregates;

namespace StartupRegistryService.Infrastructure.Persistence;

public sealed class StartupRepository(StartupDbContext context) : IStartupRepository
{
    public async Task<Startup?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await context.Startups.FindAsync([id], cancellationToken);

    public async Task<bool> ExistsByVatNumberAsync(string vatNumber, CancellationToken cancellationToken = default) =>
        await context.Startups.AnyAsync(s => s.VatNumber.Value == vatNumber, cancellationToken);

    public async Task SaveAsync(Startup startup, CancellationToken cancellationToken = default)
    {
        var entry = context.Entry(startup);
        if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            context.Startups.Add(startup);
        await context.SaveChangesAsync(cancellationToken);
        startup.ClearDomainEvents();
    }
}
```

Create `src/Services/StartupRegistryService/Infrastructure/Cache/StartupCache.cs`:
```csharp
using System.Text.Json;
using StackExchange.Redis;
using StartupRegistryService.Application.Abstractions;
using StartupRegistryService.Application.Queries.GetStartup;

namespace StartupRegistryService.Infrastructure.Cache;

public sealed class StartupCache(IConnectionMultiplexer redis) : IStartupCache
{
    private readonly IDatabase _db = redis.GetDatabase();
    private static string Key(Guid id) => $"startup:{id}:profile";

    public async Task<StartupDto?> GetAsync(Guid startupId, CancellationToken cancellationToken = default)
    {
        var value = await _db.StringGetAsync(Key(startupId));
        return value.IsNullOrEmpty ? null : JsonSerializer.Deserialize<StartupDto>(value!);
    }

    public async Task SetAsync(StartupDto dto, CancellationToken cancellationToken = default) =>
        await _db.StringSetAsync(Key(dto.Id), JsonSerializer.Serialize(dto), TimeSpan.FromMinutes(5));

    public async Task InvalidateAsync(Guid startupId, CancellationToken cancellationToken = default) =>
        await _db.KeyDeleteAsync(Key(startupId));
}
```

- [ ] **Step 11: Implement API**

Create `src/Services/StartupRegistryService/Api/Controllers/StartupsController.cs`:
```csharp
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StartupRegistryService.Application.Commands.RegisterStartup;
using StartupRegistryService.Application.Queries.GetStartup;

namespace StartupRegistryService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class StartupsController(ISender sender) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register(RegisterStartupCommand command, CancellationToken ct)
    {
        var result = await sender.Send(command, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value }, result.Value)
            : BadRequest(result.Error);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(StartupDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new GetStartupQuery(id), ct);
        return result.IsSuccess ? Ok(result.Value) : NotFound(result.Error);
    }
}
```

Create `src/Services/StartupRegistryService/Api/Program.cs`:
```csharp
using FluentValidation;
using HealthChecks.UI.Client;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Formatting.Json;
using StackExchange.Redis;
using StartupRegistryService.Application.Abstractions;
using StartupRegistryService.Application.Commands.RegisterStartup;
using StartupRegistryService.Infrastructure.Cache;
using StartupRegistryService.Infrastructure.Persistence;
using System.Text;

Log.Logger = new LoggerConfiguration().WriteTo.Console(new JsonFormatter()).CreateBootstrapLogger();

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) =>
    cfg.ReadFrom.Configuration(ctx.Configuration)
       .Enrich.FromLogContext()
       .Enrich.WithProperty("Service", "StartupRegistryService")
       .WriteTo.Console(new JsonFormatter()));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(RegisterStartupCommand).Assembly));
builder.Services.AddValidatorsFromAssembly(typeof(RegisterStartupCommand).Assembly);

builder.Services.AddDbContext<StartupDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Database")));

builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect(builder.Configuration.GetConnectionString("Redis")!));

builder.Services.AddScoped<IStartupRepository, StartupRepository>();
builder.Services.AddScoped<IStartupCache, StartupCache>();

builder.Services.AddMassTransit(x =>
{
    x.UsingRabbitMq((ctx, cfg) =>
    {
        cfg.Host(builder.Configuration["RabbitMq:Host"], builder.Configuration["RabbitMq:VHost"], h =>
        {
            h.Username(builder.Configuration["RabbitMq:User"]!);
            h.Password(builder.Configuration["RabbitMq:Password"]!);
        });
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
    await scope.ServiceProvider.GetRequiredService<StartupDbContext>().Database.MigrateAsync();

app.Run();
```

Create `src/Services/StartupRegistryService/Api/appsettings.json`:
```json
{
  "ConnectionStrings": {
    "Database": "Host=localhost;Port=5432;Database=startup_registry_db;Username=ApplyCore;Password=dev_password_change_me",
    "Redis": "localhost:6379,password=dev_redis_pw"
  },
  "RabbitMq": {
    "Host": "localhost", "VHost": "/",
    "User": "ApplyCore", "Password": "dev_rabbit_pw"
  },
  "Jwt": {
    "Secret": "dev-jwt-secret-at-least-32-chars-long!!",
    "Issuer": "ApplyCore", "Audience": "ApplyCore-clients"
  },
  "Serilog": { "MinimumLevel": { "Default": "Information" } }
}
```

- [ ] **Step 12: Add EF migration**

```bash
dotnet ef migrations add Initial \
  --project src/Services/StartupRegistryService/Infrastructure \
  --startup-project src/Services/StartupRegistryService/Api \
  --output-dir Persistence/Migrations
```

- [ ] **Step 13: Create Dockerfile**

Create `src/Services/StartupRegistryService/Api/Dockerfile`:
```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["Services/StartupRegistryService/Api/Api.csproj", "Services/StartupRegistryService/Api/"]
COPY ["Services/StartupRegistryService/Application/Application.csproj", "Services/StartupRegistryService/Application/"]
COPY ["Services/StartupRegistryService/Domain/Domain.csproj", "Services/StartupRegistryService/Domain/"]
COPY ["Services/StartupRegistryService/Contracts/Contracts.csproj", "Services/StartupRegistryService/Contracts/"]
COPY ["Services/StartupRegistryService/Infrastructure/Infrastructure.csproj", "Services/StartupRegistryService/Infrastructure/"]
COPY ["SharedKernel/SharedKernel.csproj", "SharedKernel/"]
RUN dotnet restore "Services/StartupRegistryService/Api/Api.csproj"
COPY . .
RUN dotnet publish "Services/StartupRegistryService/Api/Api.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
USER appuser
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Api.dll"]
```

- [ ] **Step 14: Add to docker-compose.yml**

```yaml
  startup-registry-service:
    build:
      context: ./src
      dockerfile: Services/StartupRegistryService/Api/Dockerfile
    ports:
      - "5002:8080"
    environment:
      - ConnectionStrings__Database=Host=postgres;Port=5432;Database=startup_registry_db;Username=ApplyCore;Password=${POSTGRES_PASSWORD}
      - ConnectionStrings__Redis=redis:6379,password=${REDIS_PASSWORD}
      - RabbitMq__Host=rabbitmq
      - RabbitMq__User=${RABBITMQ_USER}
      - RabbitMq__Password=${RABBITMQ_PASSWORD}
      - Jwt__Secret=${JWT_SECRET}
      - Jwt__Issuer=ApplyCore
      - Jwt__Audience=ApplyCore-clients
    depends_on:
      postgres: { condition: service_healthy }
      redis: { condition: service_healthy }
      rabbitmq: { condition: service_healthy }
```

- [ ] **Step 15: Commit**



---

## Task 6: IncentiveProgramService

**Files:**
- Create: `src/Services/IncentiveProgramService/Domain/Domain.csproj`
- Create: `src/Services/IncentiveProgramService/Domain/Aggregates/IncentiveProgram.cs`
- Create: `src/Services/IncentiveProgramService/Domain/ValueObjects/ProgramStatus.cs`
- Create: `src/Services/IncentiveProgramService/Domain/Events/IncentiveProgramCreated.cs`
- Create: `src/Services/IncentiveProgramService/Application/Application.csproj`
- Create: `src/Services/IncentiveProgramService/Application/Abstractions/IProgramRepository.cs`
- Create: `src/Services/IncentiveProgramService/Application/Commands/CreateProgram/CreateProgramCommand.cs`
- Create: `src/Services/IncentiveProgramService/Application/Commands/CreateProgram/CreateProgramHandler.cs`
- Create: `src/Services/IncentiveProgramService/Application/Commands/CreateProgram/CreateProgramValidator.cs`
- Create: `src/Services/IncentiveProgramService/Application/Queries/GetPrograms/GetProgramsQuery.cs`
- Create: `src/Services/IncentiveProgramService/Application/Queries/GetPrograms/GetProgramsHandler.cs`
- Create: `src/Services/IncentiveProgramService/Application/Queries/GetPrograms/ProgramDto.cs`
- Create: `src/Services/IncentiveProgramService/Infrastructure/Infrastructure.csproj`
- Create: `src/Services/IncentiveProgramService/Infrastructure/Persistence/ProgramDbContext.cs`
- Create: `src/Services/IncentiveProgramService/Infrastructure/Persistence/ProgramRepository.cs`
- Create: `src/Services/IncentiveProgramService/Api/Api.csproj`
- Create: `src/Services/IncentiveProgramService/Api/Program.cs`
- Create: `src/Services/IncentiveProgramService/Api/Controllers/ProgramsController.cs`
- Create: `src/Services/IncentiveProgramService/Api/Dockerfile`
- Create: `tests/IncentiveProgramService.Tests/IncentiveProgramService.Tests.csproj`
- Create: `tests/IncentiveProgramService.Tests/Domain/IncentiveProgramTests.cs`
- Create: `tests/IncentiveProgramService.Tests/Application/CreateProgramHandlerTests.cs`

- [ ] **Step 1: Scaffold projects**

```bash
dotnet new classlib -n Domain -o src/Services/IncentiveProgramService/Domain --framework net9.0
dotnet new classlib -n Application -o src/Services/IncentiveProgramService/Application --framework net9.0
dotnet new classlib -n Infrastructure -o src/Services/IncentiveProgramService/Infrastructure --framework net9.0
dotnet new webapi -n Api -o src/Services/IncentiveProgramService/Api --framework net9.0
dotnet new xunit -n IncentiveProgramService.Tests -o tests/IncentiveProgramService.Tests --framework net9.0

dotnet sln add src/Services/IncentiveProgramService/Domain/Domain.csproj
dotnet sln add src/Services/IncentiveProgramService/Application/Application.csproj
dotnet sln add src/Services/IncentiveProgramService/Infrastructure/Infrastructure.csproj
dotnet sln add src/Services/IncentiveProgramService/Api/Api.csproj
dotnet sln add tests/IncentiveProgramService.Tests/IncentiveProgramService.Tests.csproj
```

- [ ] **Step 2: Configure project files**

`src/Services/IncentiveProgramService/Domain/Domain.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>IncentiveProgramService.Domain</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\..\..\SharedKernel\SharedKernel.csproj" />
  </ItemGroup>
</Project>
```

`src/Services/IncentiveProgramService/Application/Application.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>IncentiveProgramService.Application</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="MediatR" Version="12.4.1" />
    <PackageReference Include="FluentValidation" Version="11.11.0" />
    <ProjectReference Include="..\Domain\Domain.csproj" />
    <ProjectReference Include="..\..\..\..\SharedKernel\SharedKernel.csproj" />
  </ItemGroup>
</Project>
```

`src/Services/IncentiveProgramService/Infrastructure/Infrastructure.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>IncentiveProgramService.Infrastructure</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="9.0.4" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="9.0.4">
      <PrivateAssets>all</PrivateAssets>
    </PackageReference>
    <PackageReference Include="StackExchange.Redis" Version="2.8.24" />
    <ProjectReference Include="..\Application\Application.csproj" />
  </ItemGroup>
</Project>
```

`src/Services/IncentiveProgramService/Api/Api.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>IncentiveProgramService.Api</RootNamespace>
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
    <ProjectReference Include="..\Application\Application.csproj" />
    <ProjectReference Include="..\Infrastructure\Infrastructure.csproj" />
  </ItemGroup>
</Project>
```

`tests/IncentiveProgramService.Tests/IncentiveProgramService.Tests.csproj`:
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
    <ProjectReference Include="..\..\src\Services\IncentiveProgramService\Application\Application.csproj" />
    <ProjectReference Include="..\..\src\Services\IncentiveProgramService\Domain\Domain.csproj" />
  </ItemGroup>
</Project>
```

- [ ] **Step 3: Write failing domain tests**

Create `tests/IncentiveProgramService.Tests/Domain/IncentiveProgramTests.cs`:
```csharp
using FluentAssertions;
using IncentiveProgramService.Domain.Aggregates;
using IncentiveProgramService.Domain.Events;
using IncentiveProgramService.Domain.ValueObjects;

namespace IncentiveProgramService.Tests.Domain;

public class IncentiveProgramTests
{
    [Fact]
    public void Create_RaisesIncentiveProgramCreatedEvent()
    {
        var program = IncentiveProgram.Create("PROG-001", "Seed Fund 2026",
            1_000_000m, DateOnly.Parse("2026-12-31"));

        program.Code.Should().Be("PROG-001");
        program.Status.Should().Be(ProgramStatus.Open);
        program.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<IncentiveProgramCreated>();
    }

    [Fact]
    public void Close_ChangesStatusToClosed()
    {
        var program = IncentiveProgram.Create("PROG-001", "Seed Fund",
            1_000_000m, DateOnly.Parse("2026-12-31"));
        program.Close();
        program.Status.Should().Be(ProgramStatus.Closed);
    }
}
```

- [ ] **Step 4: Run tests — expect FAIL**

```bash
dotnet test tests/IncentiveProgramService.Tests -v minimal
```
Expected: build errors.

- [ ] **Step 5: Implement domain**

Create `src/Services/IncentiveProgramService/Domain/ValueObjects/ProgramStatus.cs`:
```csharp
namespace IncentiveProgramService.Domain.ValueObjects;

public enum ProgramStatus { Open, Closed, Suspended }
```

Create `src/Services/IncentiveProgramService/Domain/Events/IncentiveProgramCreated.cs`:
```csharp
using SharedKernel.Domain;

namespace IncentiveProgramService.Domain.Events;

public sealed record IncentiveProgramCreated(
    Guid ProgramId, string Code, string Title, decimal TotalBudget) : DomainEvent;
```

Create `src/Services/IncentiveProgramService/Domain/Aggregates/IncentiveProgram.cs`:
```csharp
using IncentiveProgramService.Domain.Events;
using IncentiveProgramService.Domain.ValueObjects;
using SharedKernel.Domain;

namespace IncentiveProgramService.Domain.Aggregates;

public sealed class IncentiveProgram : AggregateRoot<Guid>
{
    public string Code { get; private set; } = null!;
    public string Title { get; private set; } = null!;
    public decimal TotalBudget { get; private set; }
    public DateOnly Deadline { get; private set; }
    public ProgramStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private IncentiveProgram() { }

    public static IncentiveProgram Create(string code, string title, decimal totalBudget, DateOnly deadline)
    {
        var program = new IncentiveProgram
        {
            Id = Guid.NewGuid(),
            Code = code,
            Title = title,
            TotalBudget = totalBudget,
            Deadline = deadline,
            Status = ProgramStatus.Open,
            CreatedAt = DateTimeOffset.UtcNow
        };
        program.RaiseDomainEvent(new IncentiveProgramCreated(program.Id, code, title, totalBudget));
        return program;
    }

    public void Close() => Status = ProgramStatus.Closed;
    public void Suspend() => Status = ProgramStatus.Suspended;

    protected override void Apply(DomainEvent domainEvent) { }
}
```

- [ ] **Step 6: Write failing handler tests**

Create `tests/IncentiveProgramService.Tests/Application/CreateProgramHandlerTests.cs`:
```csharp
using FluentAssertions;
using IncentiveProgramService.Application.Abstractions;
using IncentiveProgramService.Application.Commands.CreateProgram;
using IncentiveProgramService.Domain.Aggregates;
using NSubstitute;

namespace IncentiveProgramService.Tests.Application;

public class CreateProgramHandlerTests
{
    private readonly IProgramRepository _repository = Substitute.For<IProgramRepository>();

    [Fact]
    public async Task Handle_ValidCommand_PersistsAndReturnsId()
    {
        _repository.ExistsByCodeAsync("PROG-001", Arg.Any<CancellationToken>()).Returns(false);

        var handler = new CreateProgramHandler(_repository);
        var result = await handler.Handle(
            new CreateProgramCommand("PROG-001", "Seed Fund", 1_000_000m, DateOnly.Parse("2026-12-31")),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _repository.Received(1).SaveAsync(Arg.Any<IncentiveProgram>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_DuplicateCode_ReturnsFailure()
    {
        _repository.ExistsByCodeAsync("PROG-001", Arg.Any<CancellationToken>()).Returns(true);

        var handler = new CreateProgramHandler(_repository);
        var result = await handler.Handle(
            new CreateProgramCommand("PROG-001", "Seed Fund", 1_000_000m, DateOnly.Parse("2026-12-31")),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
    }
}
```

- [ ] **Step 7: Implement application layer**

Create `src/Services/IncentiveProgramService/Application/Abstractions/IProgramRepository.cs`:
```csharp
using IncentiveProgramService.Domain.Aggregates;

namespace IncentiveProgramService.Application.Abstractions;

public interface IProgramRepository
{
    Task<IncentiveProgram?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<IncentiveProgram>> GetAllOpenAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(IncentiveProgram program, CancellationToken cancellationToken = default);
}
```

Create `src/Services/IncentiveProgramService/Application/Queries/GetPrograms/ProgramDto.cs`:
```csharp
namespace IncentiveProgramService.Application.Queries.GetPrograms;

public sealed record ProgramDto(
    Guid Id, string Code, string Title,
    decimal TotalBudget, DateOnly Deadline, string Status);
```

Create `src/Services/IncentiveProgramService/Application/Queries/GetPrograms/GetProgramsQuery.cs`:
```csharp
using SharedKernel.Application;

namespace IncentiveProgramService.Application.Queries.GetPrograms;

public sealed record GetProgramsQuery : IQuery<IReadOnlyList<ProgramDto>>;
```

Create `src/Services/IncentiveProgramService/Application/Queries/GetPrograms/GetProgramsHandler.cs`:
```csharp
using IncentiveProgramService.Application.Abstractions;
using MediatR;
using SharedKernel.Application;

namespace IncentiveProgramService.Application.Queries.GetPrograms;

public sealed class GetProgramsHandler(IProgramRepository repository)
    : IRequestHandler<GetProgramsQuery, Result<IReadOnlyList<ProgramDto>>>
{
    public async Task<Result<IReadOnlyList<ProgramDto>>> Handle(
        GetProgramsQuery request, CancellationToken cancellationToken)
    {
        var programs = await repository.GetAllOpenAsync(cancellationToken);
        var dtos = programs.Select(p =>
            new ProgramDto(p.Id, p.Code, p.Title, p.TotalBudget, p.Deadline, p.Status.ToString()))
            .ToList();
        return Result.Success<IReadOnlyList<ProgramDto>>(dtos);
    }
}
```

Create `src/Services/IncentiveProgramService/Application/Commands/CreateProgram/CreateProgramCommand.cs`:
```csharp
using SharedKernel.Application;

namespace IncentiveProgramService.Application.Commands.CreateProgram;

public sealed record CreateProgramCommand(
    string Code, string Title, decimal TotalBudget, DateOnly Deadline) : ICommand<Guid>;
```

Create `src/Services/IncentiveProgramService/Application/Commands/CreateProgram/CreateProgramValidator.cs`:
```csharp
using FluentValidation;

namespace IncentiveProgramService.Application.Commands.CreateProgram;

public sealed class CreateProgramValidator : AbstractValidator<CreateProgramCommand>
{
    public CreateProgramValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(255);
        RuleFor(x => x.TotalBudget).GreaterThan(0);
        RuleFor(x => x.Deadline).GreaterThan(DateOnly.FromDateTime(DateTime.UtcNow));
    }
}
```

Create `src/Services/IncentiveProgramService/Application/Commands/CreateProgram/CreateProgramHandler.cs`:
```csharp
using IncentiveProgramService.Application.Abstractions;
using IncentiveProgramService.Domain.Aggregates;
using MediatR;
using SharedKernel.Application;

namespace IncentiveProgramService.Application.Commands.CreateProgram;

public sealed class CreateProgramHandler(IProgramRepository repository)
    : IRequestHandler<CreateProgramCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateProgramCommand request, CancellationToken cancellationToken)
    {
        var exists = await repository.ExistsByCodeAsync(request.Code, cancellationToken);
        if (exists)
            return Result.Failure<Guid>($"A program with code '{request.Code}' already exists.");

        var program = IncentiveProgram.Create(request.Code, request.Title, request.TotalBudget, request.Deadline);
        await repository.SaveAsync(program, cancellationToken);
        return Result.Success(program.Id);
    }
}
```

- [ ] **Step 8: Run tests — expect PASS**

```bash
dotnet test tests/IncentiveProgramService.Tests -v minimal
```
Expected: `4 passed, 0 failed`

- [ ] **Step 9: Implement infrastructure**

Create `src/Services/IncentiveProgramService/Infrastructure/Persistence/ProgramDbContext.cs`:
```csharp
using IncentiveProgramService.Domain.Aggregates;
using IncentiveProgramService.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace IncentiveProgramService.Infrastructure.Persistence;

public sealed class ProgramDbContext(DbContextOptions<ProgramDbContext> options) : DbContext(options)
{
    public DbSet<IncentiveProgram> Programs => Set<IncentiveProgram>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<IncentiveProgram>(b =>
        {
            b.ToTable("incentive_programs");
            b.HasKey(p => p.Id);
            b.Property(p => p.Id).ValueGeneratedNever();
            b.Property(p => p.Code).HasColumnName("code").HasMaxLength(50).IsRequired();
            b.Property(p => p.Title).HasColumnName("title").HasMaxLength(255).IsRequired();
            b.Property(p => p.TotalBudget).HasColumnName("total_budget").HasPrecision(15, 2);
            b.Property(p => p.Deadline).HasColumnName("deadline");
            b.Property(p => p.Status).HasColumnName("status")
                .HasConversion<string>().HasMaxLength(50);
            b.Property(p => p.CreatedAt).HasColumnName("created_at");
            b.HasIndex(p => p.Code).IsUnique();
            b.Ignore(p => p.DomainEvents);
            b.Ignore(p => p.Version);
        });
    }
}
```

Create `src/Services/IncentiveProgramService/Infrastructure/Persistence/ProgramRepository.cs`:
```csharp
using IncentiveProgramService.Application.Abstractions;
using IncentiveProgramService.Domain.Aggregates;
using IncentiveProgramService.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace IncentiveProgramService.Infrastructure.Persistence;

public sealed class ProgramRepository(ProgramDbContext context) : IProgramRepository
{
    public async Task<IncentiveProgram?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await context.Programs.FindAsync([id], cancellationToken);

    public async Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default) =>
        await context.Programs.AnyAsync(p => p.Code == code, cancellationToken);

    public async Task<IReadOnlyList<IncentiveProgram>> GetAllOpenAsync(CancellationToken cancellationToken = default) =>
        await context.Programs
            .Where(p => p.Status == ProgramStatus.Open)
            .ToListAsync(cancellationToken);

    public async Task SaveAsync(IncentiveProgram program, CancellationToken cancellationToken = default)
    {
        var entry = context.Entry(program);
        if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            context.Programs.Add(program);
        await context.SaveChangesAsync(cancellationToken);
        program.ClearDomainEvents();
    }
}
```

- [ ] **Step 10: Implement API controller**

Create `src/Services/IncentiveProgramService/Api/Controllers/ProgramsController.cs`:
```csharp
using IncentiveProgramService.Application.Commands.CreateProgram;
using IncentiveProgramService.Application.Queries.GetPrograms;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IncentiveProgramService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class ProgramsController(ISender sender) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateProgramCommand command, CancellationToken ct)
    {
        var result = await sender.Send(command, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetAll), new { }, result.Value)
            : BadRequest(result.Error);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ProgramDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var result = await sender.Send(new GetProgramsQuery(), ct);
        return Ok(result.Value);
    }
}
```

- [ ] **Step 11: Add EF migration and Dockerfile**

```bash
dotnet ef migrations add Initial \
  --project src/Services/IncentiveProgramService/Infrastructure \
  --startup-project src/Services/IncentiveProgramService/Api \
  --output-dir Persistence/Migrations
```

Create `src/Services/IncentiveProgramService/Api/Dockerfile` (same pattern as StartupRegistryService, substitute all `StartupRegistryService` with `IncentiveProgramService`):
```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["Services/IncentiveProgramService/Api/Api.csproj", "Services/IncentiveProgramService/Api/"]
COPY ["Services/IncentiveProgramService/Application/Application.csproj", "Services/IncentiveProgramService/Application/"]
COPY ["Services/IncentiveProgramService/Domain/Domain.csproj", "Services/IncentiveProgramService/Domain/"]
COPY ["Services/IncentiveProgramService/Infrastructure/Infrastructure.csproj", "Services/IncentiveProgramService/Infrastructure/"]
COPY ["SharedKernel/SharedKernel.csproj", "SharedKernel/"]
RUN dotnet restore "Services/IncentiveProgramService/Api/Api.csproj"
COPY . .
RUN dotnet publish "Services/IncentiveProgramService/Api/Api.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
USER appuser
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Api.dll"]
```

- [ ] **Step 12: Commit**


---

## Task 7: ApplicationService (Event Sourcing)

**Files:**
- Create: `src/Services/ApplicationService/Domain/Domain.csproj`
- Create: `src/Services/ApplicationService/Domain/Aggregates/Application.cs`
- Create: `src/Services/ApplicationService/Domain/ValueObjects/ApplicationStatus.cs`
- Create: `src/Services/ApplicationService/Domain/Events/ApplicationSubmitted.cs`
- Create: `src/Services/ApplicationService/Domain/Events/ApplicationApproved.cs`
- Create: `src/Services/ApplicationService/Domain/Events/ApplicationRejected.cs`
- Create: `src/Services/ApplicationService/Domain/Events/ApplicationStatusUpdated.cs`
- Create: `src/Services/ApplicationService/Contracts/Contracts.csproj`
- Create: `src/Services/ApplicationService/Contracts/IntegrationEvents.cs`
- Create: `src/Services/ApplicationService/Application/Application.csproj`
- Create: `src/Services/ApplicationService/Application/Abstractions/IApplicationRepository.cs`
- Create: `src/Services/ApplicationService/Application/Commands/SubmitApplication/SubmitApplicationCommand.cs`
- Create: `src/Services/ApplicationService/Application/Commands/SubmitApplication/SubmitApplicationHandler.cs`
- Create: `src/Services/ApplicationService/Application/Commands/SubmitApplication/SubmitApplicationValidator.cs`
- Create: `src/Services/ApplicationService/Application/Commands/UpdateApplicationStatus/UpdateApplicationStatusCommand.cs`
- Create: `src/Services/ApplicationService/Application/Commands/UpdateApplicationStatus/UpdateApplicationStatusHandler.cs`
- Create: `src/Services/ApplicationService/Application/Queries/GetApplication/GetApplicationQuery.cs`
- Create: `src/Services/ApplicationService/Application/Queries/GetApplication/GetApplicationHandler.cs`
- Create: `src/Services/ApplicationService/Application/Queries/GetApplication/ApplicationDto.cs`
- Create: `src/Services/ApplicationService/Application/Consumers/EvaluationCompletedConsumer.cs`
- Create: `src/Services/ApplicationService/Application/Consumers/DisbursementResultConsumer.cs`
- Create: `src/Services/ApplicationService/Infrastructure/Infrastructure.csproj`
- Create: `src/Services/ApplicationService/Infrastructure/EventStore/MongoEventStore.cs`
- Create: `src/Services/ApplicationService/Infrastructure/EventStore/StoredEvent.cs`
- Create: `src/Services/ApplicationService/Infrastructure/Persistence/ApplicationReadDbContext.cs`
- Create: `src/Services/ApplicationService/Infrastructure/Persistence/ApplicationReadRepository.cs`
- Create: `src/Services/ApplicationService/Infrastructure/Persistence/ApplicationReadModel.cs`
- Create: `src/Services/ApplicationService/Api/Api.csproj`
- Create: `src/Services/ApplicationService/Api/Program.cs`
- Create: `src/Services/ApplicationService/Api/Controllers/ApplicationsController.cs`
- Create: `src/Services/ApplicationService/Api/Dockerfile`
- Create: `tests/ApplicationService.Tests/ApplicationService.Tests.csproj`
- Create: `tests/ApplicationService.Tests/Domain/ApplicationAggregateTests.cs`
- Create: `tests/ApplicationService.Tests/Application/SubmitApplicationHandlerTests.cs`

- [ ] **Step 1: Scaffold projects**

```bash
dotnet new classlib -n Domain -o src/Services/ApplicationService/Domain --framework net9.0
dotnet new classlib -n Application -o src/Services/ApplicationService/Application --framework net9.0
dotnet new classlib -n Contracts -o src/Services/ApplicationService/Contracts --framework net9.0
dotnet new classlib -n Infrastructure -o src/Services/ApplicationService/Infrastructure --framework net9.0
dotnet new webapi -n Api -o src/Services/ApplicationService/Api --framework net9.0
dotnet new xunit -n ApplicationService.Tests -o tests/ApplicationService.Tests --framework net9.0

dotnet sln add src/Services/ApplicationService/Domain/Domain.csproj
dotnet sln add src/Services/ApplicationService/Application/Application.csproj
dotnet sln add src/Services/ApplicationService/Contracts/Contracts.csproj
dotnet sln add src/Services/ApplicationService/Infrastructure/Infrastructure.csproj
dotnet sln add src/Services/ApplicationService/Api/Api.csproj
dotnet sln add tests/ApplicationService.Tests/ApplicationService.Tests.csproj
```

- [ ] **Step 2: Configure project files**

`src/Services/ApplicationService/Domain/Domain.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>ApplicationService.Domain</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\..\..\SharedKernel\SharedKernel.csproj" />
  </ItemGroup>
</Project>
```

`src/Services/ApplicationService/Infrastructure/Infrastructure.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>ApplicationService.Infrastructure</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="9.0.4" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="9.0.4">
      <PrivateAssets>all</PrivateAssets>
    </PackageReference>
    <PackageReference Include="MongoDB.Driver" Version="3.1.0" />
    <PackageReference Include="MassTransit.RabbitMQ" Version="8.3.6" />
    <ProjectReference Include="..\Application\Application.csproj" />
  </ItemGroup>
</Project>
```

`src/Services/ApplicationService/Application/Application.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>ApplicationService.Application</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="MediatR" Version="12.4.1" />
    <PackageReference Include="FluentValidation" Version="11.11.0" />
    <PackageReference Include="MassTransit" Version="8.3.6" />
    <ProjectReference Include="..\Domain\Domain.csproj" />
    <ProjectReference Include="..\Contracts\Contracts.csproj" />
    <ProjectReference Include="..\..\..\..\SharedKernel\SharedKernel.csproj" />
  </ItemGroup>
</Project>
```

`tests/ApplicationService.Tests/ApplicationService.Tests.csproj`:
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
    <ProjectReference Include="..\..\src\Services\ApplicationService\Application\Application.csproj" />
    <ProjectReference Include="..\..\src\Services\ApplicationService\Domain\Domain.csproj" />
  </ItemGroup>
</Project>
```

- [ ] **Step 3: Write failing domain tests**

Create `tests/ApplicationService.Tests/Domain/ApplicationAggregateTests.cs`:
```csharp
using ApplicationService.Domain.Aggregates;
using ApplicationService.Domain.Events;
using ApplicationService.Domain.ValueObjects;
using FluentAssertions;

namespace ApplicationService.Tests.Domain;

public class ApplicationAggregateTests
{
    [Fact]
    public void Submit_CreatesApplication_WithSubmittedStatus_AndRaisesEvent()
    {
        var startupId = Guid.NewGuid();
        var programId = Guid.NewGuid();
        var app = Application.Submit(startupId, programId, 50_000m, "We are innovative.");

        app.StartupId.Should().Be(startupId);
        app.ProgramId.Should().Be(programId);
        app.RequestedAmount.Should().Be(50_000m);
        app.Status.Should().Be(ApplicationStatus.Submitted);
        app.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<ApplicationSubmitted>();
    }

    [Fact]
    public void Approve_ChangesStatusToApproved_AndRaisesEvent()
    {
        var app = Application.Submit(Guid.NewGuid(), Guid.NewGuid(), 50_000m, "pitch");
        app.ClearDomainEvents();
        app.Approve(45_000m);

        app.Status.Should().Be(ApplicationStatus.Approved);
        app.ApprovedAmount.Should().Be(45_000m);
        app.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<ApplicationApproved>();
    }

    [Fact]
    public void Reject_ChangesStatusToRejected_AndRaisesEvent()
    {
        var app = Application.Submit(Guid.NewGuid(), Guid.NewGuid(), 50_000m, "pitch");
        app.ClearDomainEvents();
        app.Reject("Does not meet eligibility.");

        app.Status.Should().Be(ApplicationStatus.Rejected);
        app.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<ApplicationRejected>();
    }

    [Fact]
    public void RehydrateFromEvents_RestoresState()
    {
        var id = Guid.NewGuid();
        var startupId = Guid.NewGuid();
        var programId = Guid.NewGuid();

        var events = new SharedKernel.Domain.DomainEvent[]
        {
            new ApplicationSubmitted(id, startupId, programId, 50_000m, "pitch", DateTimeOffset.UtcNow),
            new ApplicationApproved(id, 45_000m, DateTimeOffset.UtcNow)
        };

        var app = Application.Rehydrate(id, events);

        app.Status.Should().Be(ApplicationStatus.Approved);
        app.ApprovedAmount.Should().Be(45_000m);
        app.Version.Should().Be(2);
    }
}
```

- [ ] **Step 4: Run tests — expect FAIL**

```bash
dotnet test tests/ApplicationService.Tests -v minimal
```
Expected: build errors.

- [ ] **Step 5: Implement domain with Event Sourcing**

Create `src/Services/ApplicationService/Domain/ValueObjects/ApplicationStatus.cs`:
```csharp
namespace ApplicationService.Domain.ValueObjects;

public enum ApplicationStatus
{
    Draft, Submitted, UnderReview, Approved, Rejected, DisbursementFailed
}
```

Create `src/Services/ApplicationService/Domain/Events/ApplicationSubmitted.cs`:
```csharp
using SharedKernel.Domain;

namespace ApplicationService.Domain.Events;

public sealed record ApplicationSubmitted(
    Guid ApplicationId, Guid StartupId, Guid ProgramId,
    decimal RequestedAmount, string Pitch,
    DateTimeOffset SubmittedAt) : DomainEvent;
```

Create `src/Services/ApplicationService/Domain/Events/ApplicationApproved.cs`:
```csharp
using SharedKernel.Domain;

namespace ApplicationService.Domain.Events;

public sealed record ApplicationApproved(
    Guid ApplicationId, decimal ApprovedAmount,
    DateTimeOffset ApprovedAt) : DomainEvent;
```

Create `src/Services/ApplicationService/Domain/Events/ApplicationRejected.cs`:
```csharp
using SharedKernel.Domain;

namespace ApplicationService.Domain.Events;

public sealed record ApplicationRejected(
    Guid ApplicationId, string Reason,
    DateTimeOffset RejectedAt) : DomainEvent;
```

Create `src/Services/ApplicationService/Domain/Events/ApplicationStatusUpdated.cs`:
```csharp
using SharedKernel.Domain;

namespace ApplicationService.Domain.Events;

public sealed record ApplicationStatusUpdated(
    Guid ApplicationId, string NewStatus,
    DateTimeOffset UpdatedAt) : DomainEvent;
```

Create `src/Services/ApplicationService/Domain/Aggregates/Application.cs`:
```csharp
using ApplicationService.Domain.Events;
using ApplicationService.Domain.ValueObjects;
using SharedKernel.Domain;

namespace ApplicationService.Domain.Aggregates;

public sealed class Application : AggregateRoot<Guid>
{
    public Guid StartupId { get; private set; }
    public Guid ProgramId { get; private set; }
    public decimal RequestedAmount { get; private set; }
    public decimal? ApprovedAmount { get; private set; }
    public string Pitch { get; private set; } = null!;
    public ApplicationStatus Status { get; private set; }
    public DateTimeOffset SubmittedAt { get; private set; }

    private Application() { }

    public static Application Submit(Guid startupId, Guid programId,
        decimal requestedAmount, string pitch)
    {
        var app = new Application { Id = Guid.NewGuid() };
        app.RaiseDomainEvent(new ApplicationSubmitted(
            app.Id, startupId, programId, requestedAmount, pitch, DateTimeOffset.UtcNow));
        return app;
    }

    public void Approve(decimal approvedAmount) =>
        RaiseDomainEvent(new ApplicationApproved(Id, approvedAmount, DateTimeOffset.UtcNow));

    public void Reject(string reason) =>
        RaiseDomainEvent(new ApplicationRejected(Id, reason, DateTimeOffset.UtcNow));

    public void MarkDisbursementFailed() =>
        RaiseDomainEvent(new ApplicationStatusUpdated(Id,
            ApplicationStatus.DisbursementFailed.ToString(), DateTimeOffset.UtcNow));

    // Rehydrates aggregate by replaying persisted domain events (Event Sourcing)
    public static Application Rehydrate(Guid id, IEnumerable<DomainEvent> events)
    {
        var app = new Application { Id = id };
        foreach (var evt in events)
        {
            app.Apply(evt);
            app.Version++;
        }
        return app;
    }

    protected override void Apply(DomainEvent domainEvent)
    {
        switch (domainEvent)
        {
            case ApplicationSubmitted e:
                StartupId = e.StartupId;
                ProgramId = e.ProgramId;
                RequestedAmount = e.RequestedAmount;
                Pitch = e.Pitch;
                Status = ApplicationStatus.Submitted;
                SubmittedAt = e.SubmittedAt;
                break;
            case ApplicationApproved e:
                ApprovedAmount = e.ApprovedAmount;
                Status = ApplicationStatus.Approved;
                break;
            case ApplicationRejected:
                Status = ApplicationStatus.Rejected;
                break;
            case ApplicationStatusUpdated e when
                Enum.TryParse<ApplicationStatus>(e.NewStatus, out var parsed):
                Status = parsed;
                break;
        }
    }
}
```

- [ ] **Step 6: Run domain tests — expect PASS**

```bash
dotnet test tests/ApplicationService.Tests -v minimal
```
Expected: `4 passed, 0 failed`

- [ ] **Step 7: Implement integration event contracts**

Create `src/Services/ApplicationService/Contracts/IntegrationEvents.cs`:
```csharp
namespace ApplicationService.Contracts;

public sealed record ApplicationSubmittedIntegrationEvent(
    Guid ApplicationId, Guid StartupId, Guid ProgramId,
    decimal RequestedAmount, DateTimeOffset SubmittedAt);

public sealed record ApplicationApprovedIntegrationEvent(
    Guid ApplicationId, Guid StartupId, decimal ApprovedAmount, DateTimeOffset ApprovedAt);

public sealed record ApplicationRejectedIntegrationEvent(
    Guid ApplicationId, string Reason, DateTimeOffset RejectedAt);
```

- [ ] **Step 8: Implement application abstractions and command**

Create `src/Services/ApplicationService/Application/Abstractions/IApplicationRepository.cs`:
```csharp
using ApplicationService.Domain.Aggregates;

namespace ApplicationService.Application.Abstractions;

public interface IApplicationRepository
{
    Task<Application?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task SaveAsync(Application application, CancellationToken cancellationToken = default);
}
```

Create `src/Services/ApplicationService/Application/Queries/GetApplication/ApplicationDto.cs`:
```csharp
namespace ApplicationService.Application.Queries.GetApplication;

public sealed record ApplicationDto(
    Guid Id, Guid StartupId, Guid ProgramId,
    decimal RequestedAmount, decimal? ApprovedAmount,
    string Status, DateTimeOffset SubmittedAt, int Version);
```

Create `src/Services/ApplicationService/Application/Commands/SubmitApplication/SubmitApplicationCommand.cs`:
```csharp
using SharedKernel.Application;

namespace ApplicationService.Application.Commands.SubmitApplication;

public sealed record SubmitApplicationCommand(
    Guid StartupId, Guid ProgramId,
    decimal RequestedAmount, string Pitch) : ICommand<Guid>;
```

Create `src/Services/ApplicationService/Application/Commands/SubmitApplication/SubmitApplicationValidator.cs`:
```csharp
using FluentValidation;

namespace ApplicationService.Application.Commands.SubmitApplication;

public sealed class SubmitApplicationValidator : AbstractValidator<SubmitApplicationCommand>
{
    public SubmitApplicationValidator()
    {
        RuleFor(x => x.StartupId).NotEmpty();
        RuleFor(x => x.ProgramId).NotEmpty();
        RuleFor(x => x.RequestedAmount).GreaterThan(0);
        RuleFor(x => x.Pitch).NotEmpty().MaximumLength(5000);
    }
}
```

Create `src/Services/ApplicationService/Application/Commands/SubmitApplication/SubmitApplicationHandler.cs`:
```csharp
using ApplicationService.Application.Abstractions;
using ApplicationService.Contracts;
using ApplicationService.Domain.Aggregates;
using MassTransit;
using MediatR;
using SharedKernel.Application;

namespace ApplicationService.Application.Commands.SubmitApplication;

public sealed class SubmitApplicationHandler(
    IApplicationRepository repository,
    IPublishEndpoint publisher) : IRequestHandler<SubmitApplicationCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(SubmitApplicationCommand request, CancellationToken cancellationToken)
    {
        var application = Application.Submit(
            request.StartupId, request.ProgramId, request.RequestedAmount, request.Pitch);

        await repository.SaveAsync(application, cancellationToken);

        await publisher.Publish(new ApplicationSubmittedIntegrationEvent(
            application.Id, application.StartupId, application.ProgramId,
            application.RequestedAmount, application.SubmittedAt), cancellationToken);

        return Result.Success(application.Id);
    }
}
```

Create `src/Services/ApplicationService/Application/Commands/UpdateApplicationStatus/UpdateApplicationStatusCommand.cs`:
```csharp
using SharedKernel.Application;

namespace ApplicationService.Application.Commands.UpdateApplicationStatus;

public sealed record UpdateApplicationStatusCommand(
    Guid ApplicationId, string NewStatus, decimal? ApprovedAmount = null, string? RejectionReason = null)
    : ICommand;
```

Create `src/Services/ApplicationService/Application/Commands/UpdateApplicationStatus/UpdateApplicationStatusHandler.cs`:
```csharp
using ApplicationService.Application.Abstractions;
using MediatR;
using SharedKernel.Application;

namespace ApplicationService.Application.Commands.UpdateApplicationStatus;

public sealed class UpdateApplicationStatusHandler(IApplicationRepository repository)
    : IRequestHandler<UpdateApplicationStatusCommand, Result>
{
    public async Task<Result> Handle(UpdateApplicationStatusCommand request, CancellationToken cancellationToken)
    {
        var app = await repository.FindByIdAsync(request.ApplicationId, cancellationToken);
        if (app is null)
            return Result.Failure($"Application {request.ApplicationId} not found.");

        switch (request.NewStatus)
        {
            case "Approved" when request.ApprovedAmount.HasValue:
                app.Approve(request.ApprovedAmount.Value);
                break;
            case "Rejected":
                app.Reject(request.RejectionReason ?? "No reason provided.");
                break;
            case "DisbursementFailed":
                app.MarkDisbursementFailed();
                break;
            default:
                return Result.Failure($"Unknown status transition: {request.NewStatus}");
        }

        await repository.SaveAsync(app, cancellationToken);
        return Result.Success();
    }
}
```

- [ ] **Step 9: Implement Event Store (MongoDB)**

Create `src/Services/ApplicationService/Infrastructure/EventStore/StoredEvent.cs`:
```csharp
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ApplicationService.Infrastructure.EventStore;

public sealed class StoredEvent
{
    [BsonId]
    public ObjectId Id { get; set; }

    [BsonElement("streamId")]
    public string StreamId { get; set; } = null!;

    [BsonElement("version")]
    public int Version { get; set; }

    [BsonElement("eventType")]
    public string EventType { get; set; } = null!;

    [BsonElement("payload")]
    public string Payload { get; set; } = null!;

    [BsonElement("occurredAt")]
    public DateTimeOffset OccurredAt { get; set; }

    [BsonElement("correlationId")]
    public string? CorrelationId { get; set; }
}
```

Create `src/Services/ApplicationService/Infrastructure/EventStore/MongoEventStore.cs`:
```csharp
using System.Text.Json;
using ApplicationService.Domain.Events;
using MongoDB.Driver;
using SharedKernel.Domain;
using SharedKernel.Infrastructure;

namespace ApplicationService.Infrastructure.EventStore;

public sealed class MongoEventStore(IMongoDatabase database) : IEventStore
{
    private readonly IMongoCollection<StoredEvent> _events =
        database.GetCollection<StoredEvent>("events");

    private static readonly Dictionary<string, Type> EventTypeMap = new()
    {
        [nameof(ApplicationSubmitted)] = typeof(ApplicationSubmitted),
        [nameof(ApplicationApproved)] = typeof(ApplicationApproved),
        [nameof(ApplicationRejected)] = typeof(ApplicationRejected),
        [nameof(ApplicationStatusUpdated)] = typeof(ApplicationStatusUpdated)
    };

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

    private static DomainEvent Deserialize(StoredEvent stored)
    {
        if (!EventTypeMap.TryGetValue(stored.EventType, out var type))
            throw new InvalidOperationException($"Unknown event type: {stored.EventType}");
        return (DomainEvent)JsonSerializer.Deserialize(stored.Payload, type)!;
    }
}
```

- [ ] **Step 10: Implement Application repository using Event Store**

Create `src/Services/ApplicationService/Infrastructure/Persistence/ApplicationReadModel.cs`:
```csharp
namespace ApplicationService.Infrastructure.Persistence;

public sealed class ApplicationReadModel
{
    public Guid Id { get; set; }
    public Guid StartupId { get; set; }
    public Guid ProgramId { get; set; }
    public decimal RequestedAmount { get; set; }
    public decimal? ApprovedAmount { get; set; }
    public string Status { get; set; } = null!;
    public DateTimeOffset SubmittedAt { get; set; }
    public int Version { get; set; }
}
```

Create `src/Services/ApplicationService/Infrastructure/Persistence/ApplicationReadDbContext.cs`:
```csharp
using Microsoft.EntityFrameworkCore;

namespace ApplicationService.Infrastructure.Persistence;

public sealed class ApplicationReadDbContext(DbContextOptions<ApplicationReadDbContext> options)
    : DbContext(options)
{
    public DbSet<ApplicationReadModel> Applications => Set<ApplicationReadModel>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ApplicationReadModel>(b =>
        {
            b.ToTable("applications");
            b.HasKey(a => a.Id);
            b.Property(a => a.Id).ValueGeneratedNever();
            b.Property(a => a.StartupId).HasColumnName("startup_id");
            b.Property(a => a.ProgramId).HasColumnName("program_id");
            b.Property(a => a.RequestedAmount).HasColumnName("requested_amount").HasPrecision(15, 2);
            b.Property(a => a.ApprovedAmount).HasColumnName("approved_amount").HasPrecision(15, 2);
            b.Property(a => a.Status).HasColumnName("status").HasMaxLength(50);
            b.Property(a => a.SubmittedAt).HasColumnName("submitted_at");
            b.Property(a => a.Version).HasColumnName("version").IsConcurrencyToken();
        });
    }
}
```

Create `src/Services/ApplicationService/Infrastructure/Persistence/ApplicationReadRepository.cs`:
```csharp
using System.Text.Json;
using ApplicationService.Application.Abstractions;
using ApplicationService.Domain.Aggregates;
using SharedKernel.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace ApplicationService.Infrastructure.Persistence;

public sealed class ApplicationReadRepository(
    ApplicationReadDbContext readContext,
    IEventStore eventStore) : IApplicationRepository
{
    private static string StreamId(Guid id) => $"application-{id}";

    public async Task<Application?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var events = await eventStore.ReadEventsAsync(StreamId(id), cancellationToken);
        if (!events.Any()) return null;
        return Application.Rehydrate(id, events);
    }

    public async Task SaveAsync(Application application, CancellationToken cancellationToken = default)
    {
        var newEvents = application.DomainEvents.ToList();
        if (!newEvents.Any()) return;

        await eventStore.AppendEventsAsync(StreamId(application.Id),
            application.Version - newEvents.Count, newEvents, cancellationToken);

        // Project read model to PostgreSQL
        var existing = await readContext.Applications.FindAsync([application.Id], cancellationToken);
        if (existing is null)
        {
            readContext.Applications.Add(new ApplicationReadModel
            {
                Id = application.Id,
                StartupId = application.StartupId,
                ProgramId = application.ProgramId,
                RequestedAmount = application.RequestedAmount,
                ApprovedAmount = application.ApprovedAmount,
                Status = application.Status.ToString(),
                SubmittedAt = application.SubmittedAt,
                Version = application.Version
            });
        }
        else
        {
            existing.Status = application.Status.ToString();
            existing.ApprovedAmount = application.ApprovedAmount;
            existing.Version = application.Version;
        }

        await readContext.SaveChangesAsync(cancellationToken);
        application.ClearDomainEvents();
    }
}
```

- [ ] **Step 11: Implement consumers for incoming events**

Create `src/Services/ApplicationService/Application/Consumers/EvaluationCompletedConsumer.cs`:
```csharp
using ApplicationService.Application.Commands.UpdateApplicationStatus;
using EvaluationService.Contracts;
using MassTransit;
using MediatR;

namespace ApplicationService.Application.Consumers;

public sealed class EvaluationCompletedConsumer(ISender sender) : IConsumer<EvaluationCompletedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<EvaluationCompletedIntegrationEvent> context)
    {
        var msg = context.Message;
        var command = msg.Outcome == "Approved"
            ? new UpdateApplicationStatusCommand(msg.ApplicationId, "Approved", msg.ApprovedAmount)
            : new UpdateApplicationStatusCommand(msg.ApplicationId, "Rejected", RejectionReason: msg.Reason);

        var result = await sender.Send(command, context.CancellationToken);
        if (result.IsFailure)
            throw new InvalidOperationException(result.Error);
    }
}
```

Create `src/Services/ApplicationService/Application/Consumers/DisbursementResultConsumer.cs`:
```csharp
using ApplicationService.Application.Commands.UpdateApplicationStatus;
using DisbursementService.Contracts;
using MassTransit;
using MediatR;

namespace ApplicationService.Application.Consumers;

public sealed class DisbursementResultConsumer(ISender sender) : IConsumer<DisbursementFailedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<DisbursementFailedIntegrationEvent> context)
    {
        var result = await sender.Send(
            new UpdateApplicationStatusCommand(context.Message.ApplicationId, "DisbursementFailed"),
            context.CancellationToken);

        if (result.IsFailure)
            throw new InvalidOperationException(result.Error);
    }
}
```

- [ ] **Step 12: Add EF migration**

```bash
dotnet ef migrations add Initial \
  --project src/Services/ApplicationService/Infrastructure \
  --startup-project src/Services/ApplicationService/Api \
  --output-dir Persistence/Migrations
```

- [ ] **Step 13: Commit**



---

## Task 8: EvaluationService

**Files:**
- Create: `src/Services/EvaluationService/Domain/Aggregates/EvaluationCase.cs`
- Create: `src/Services/EvaluationService/Domain/Events/EvaluationCompleted.cs`
- Create: `src/Services/EvaluationService/Domain/ValueObjects/EvaluationOutcome.cs`
- Create: `src/Services/EvaluationService/Contracts/IntegrationEvents.cs`
- Create: `src/Services/EvaluationService/Application/Commands/SubmitEvaluation/SubmitEvaluationCommand.cs`
- Create: `src/Services/EvaluationService/Application/Commands/SubmitEvaluation/SubmitEvaluationHandler.cs`
- Create: `src/Services/EvaluationService/Application/Commands/SubmitEvaluation/SubmitEvaluationValidator.cs`
- Create: `src/Services/EvaluationService/Application/Consumers/ApplicationSubmittedConsumer.cs`
- Create: `src/Services/EvaluationService/Infrastructure/Persistence/EvaluationDbContext.cs`
- Create: `src/Services/EvaluationService/Infrastructure/Persistence/EvaluationRepository.cs`
- All project files, Api/Program.cs, Dockerfile following same structure as previous services

- [ ] **Step 1: Scaffold projects**

```bash
dotnet new classlib -n Domain -o src/Services/EvaluationService/Domain --framework net9.0
dotnet new classlib -n Application -o src/Services/EvaluationService/Application --framework net9.0
dotnet new classlib -n Contracts -o src/Services/EvaluationService/Contracts --framework net9.0
dotnet new classlib -n Infrastructure -o src/Services/EvaluationService/Infrastructure --framework net9.0
dotnet new webapi -n Api -o src/Services/EvaluationService/Api --framework net9.0
dotnet new xunit -n EvaluationService.Tests -o tests/EvaluationService.Tests --framework net9.0

dotnet sln add src/Services/EvaluationService/Domain/Domain.csproj
dotnet sln add src/Services/EvaluationService/Application/Application.csproj
dotnet sln add src/Services/EvaluationService/Contracts/Contracts.csproj
dotnet sln add src/Services/EvaluationService/Infrastructure/Infrastructure.csproj
dotnet sln add src/Services/EvaluationService/Api/Api.csproj
dotnet sln add tests/EvaluationService.Tests/EvaluationService.Tests.csproj
```

Configure all `.csproj` files following the same pattern as StartupRegistryService (substitute namespace to `EvaluationService`). Infrastructure.csproj does NOT need MongoDB — only PostgreSQL + MassTransit.

- [ ] **Step 2: Write failing domain tests**

Create `tests/EvaluationService.Tests/Domain/EvaluationCaseTests.cs`:
```csharp
using EvaluationService.Domain.Aggregates;
using EvaluationService.Domain.Events;
using EvaluationService.Domain.ValueObjects;
using FluentAssertions;

namespace EvaluationService.Tests.Domain;

public class EvaluationCaseTests
{
    [Fact]
    public void Open_CreatesEvaluationCase_WithPendingStatus()
    {
        var applicationId = Guid.NewGuid();
        var evaluationCase = EvaluationCase.Open(applicationId);

        evaluationCase.ApplicationId.Should().Be(applicationId);
        evaluationCase.Outcome.Should().Be(EvaluationOutcome.Pending);
        evaluationCase.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Complete_WithApproved_RaisesEvaluationCompletedEvent()
    {
        var evaluationCase = EvaluationCase.Open(Guid.NewGuid());
        evaluationCase.Complete(EvaluationOutcome.Approved, 85.5m, 50_000m);

        evaluationCase.Outcome.Should().Be(EvaluationOutcome.Approved);
        evaluationCase.Score.Should().Be(85.5m);
        evaluationCase.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<EvaluationCompleted>();
    }

    [Fact]
    public void Complete_WithRejected_RaisesEvaluationCompletedEvent()
    {
        var evaluationCase = EvaluationCase.Open(Guid.NewGuid());
        evaluationCase.Complete(EvaluationOutcome.Rejected, 30m, null, "Score below threshold.");

        evaluationCase.Outcome.Should().Be(EvaluationOutcome.Rejected);
        evaluationCase.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<EvaluationCompleted>();
    }
}
```

- [ ] **Step 3: Run tests — expect FAIL**

```bash
dotnet test tests/EvaluationService.Tests -v minimal
```
Expected: build errors.

- [ ] **Step 4: Implement domain**

Create `src/Services/EvaluationService/Domain/ValueObjects/EvaluationOutcome.cs`:
```csharp
namespace EvaluationService.Domain.ValueObjects;

public enum EvaluationOutcome { Pending, Approved, Rejected, PendingRevision }
```

Create `src/Services/EvaluationService/Domain/Events/EvaluationCompleted.cs`:
```csharp
using SharedKernel.Domain;

namespace EvaluationService.Domain.Events;

public sealed record EvaluationCompleted(
    Guid EvaluationId, Guid ApplicationId,
    string Outcome, decimal Score, decimal? ApprovedAmount,
    string? Reason, DateTimeOffset CompletedAt) : DomainEvent;
```

Create `src/Services/EvaluationService/Domain/Aggregates/EvaluationCase.cs`:
```csharp
using EvaluationService.Domain.Events;
using EvaluationService.Domain.ValueObjects;
using SharedKernel.Domain;

namespace EvaluationService.Domain.Aggregates;

public sealed class EvaluationCase : AggregateRoot<Guid>
{
    public Guid ApplicationId { get; private set; }
    public EvaluationOutcome Outcome { get; private set; }
    public decimal Score { get; private set; }
    public decimal? ApprovedAmount { get; private set; }
    public string? RejectionReason { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    private EvaluationCase() { }

    public static EvaluationCase Open(Guid applicationId) =>
        new()
        {
            Id = Guid.NewGuid(),
            ApplicationId = applicationId,
            Outcome = EvaluationOutcome.Pending,
            CreatedAt = DateTimeOffset.UtcNow
        };

    public void Complete(EvaluationOutcome outcome, decimal score,
        decimal? approvedAmount = null, string? reason = null)
    {
        Score = score;
        ApprovedAmount = approvedAmount;
        RejectionReason = reason;
        CompletedAt = DateTimeOffset.UtcNow;
        RaiseDomainEvent(new EvaluationCompleted(
            Id, ApplicationId, outcome.ToString(), score,
            approvedAmount, reason, CompletedAt.Value));
    }

    protected override void Apply(DomainEvent domainEvent)
    {
        if (domainEvent is EvaluationCompleted e &&
            Enum.TryParse<EvaluationOutcome>(e.Outcome, out var parsed))
            Outcome = parsed;
    }
}
```

- [ ] **Step 5: Implement integration event contract**

Create `src/Services/EvaluationService/Contracts/IntegrationEvents.cs`:
```csharp
namespace EvaluationService.Contracts;

public sealed record EvaluationCompletedIntegrationEvent(
    Guid EvaluationId, Guid ApplicationId,
    string Outcome, decimal Score, decimal? ApprovedAmount,
    string? Reason, DateTimeOffset CompletedAt);
```

- [ ] **Step 6: Implement ApplicationSubmitted consumer**

Create `src/Services/EvaluationService/Application/Consumers/ApplicationSubmittedConsumer.cs`:
```csharp
using ApplicationService.Contracts;
using EvaluationService.Application.Abstractions;
using EvaluationService.Domain.Aggregates;
using MassTransit;

namespace EvaluationService.Application.Consumers;

public sealed class ApplicationSubmittedConsumer(IEvaluationRepository repository)
    : IConsumer<ApplicationSubmittedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<ApplicationSubmittedIntegrationEvent> context)
    {
        var evaluationCase = EvaluationCase.Open(context.Message.ApplicationId);
        await repository.SaveAsync(evaluationCase, context.CancellationToken);
    }
}
```

- [ ] **Step 7: Implement SubmitEvaluation command**

Create `src/Services/EvaluationService/Application/Commands/SubmitEvaluation/SubmitEvaluationCommand.cs`:
```csharp
using SharedKernel.Application;

namespace EvaluationService.Application.Commands.SubmitEvaluation;

public sealed record SubmitEvaluationCommand(
    Guid EvaluationId, string Outcome, decimal Score,
    decimal? ApprovedAmount = null, string? Reason = null) : ICommand;
```

Create `src/Services/EvaluationService/Application/Commands/SubmitEvaluation/SubmitEvaluationValidator.cs`:
```csharp
using FluentValidation;

namespace EvaluationService.Application.Commands.SubmitEvaluation;

public sealed class SubmitEvaluationValidator : AbstractValidator<SubmitEvaluationCommand>
{
    public SubmitEvaluationValidator()
    {
        RuleFor(x => x.EvaluationId).NotEmpty();
        RuleFor(x => x.Outcome).Must(o => o is "Approved" or "Rejected" or "PendingRevision");
        RuleFor(x => x.Score).InclusiveBetween(0, 100);
        RuleFor(x => x.ApprovedAmount).GreaterThan(0).When(x => x.Outcome == "Approved");
        RuleFor(x => x.Reason).NotEmpty().When(x => x.Outcome == "Rejected");
    }
}
```

Create `src/Services/EvaluationService/Application/Commands/SubmitEvaluation/SubmitEvaluationHandler.cs`:
```csharp
using EvaluationService.Application.Abstractions;
using EvaluationService.Contracts;
using EvaluationService.Domain.ValueObjects;
using MassTransit;
using MediatR;
using SharedKernel.Application;

namespace EvaluationService.Application.Commands.SubmitEvaluation;

public sealed class SubmitEvaluationHandler(
    IEvaluationRepository repository,
    IPublishEndpoint publisher) : IRequestHandler<SubmitEvaluationCommand, Result>
{
    public async Task<Result> Handle(SubmitEvaluationCommand request, CancellationToken cancellationToken)
    {
        var evaluation = await repository.FindByIdAsync(request.EvaluationId, cancellationToken);
        if (evaluation is null)
            return Result.Failure($"Evaluation {request.EvaluationId} not found.");

        if (!Enum.TryParse<EvaluationOutcome>(request.Outcome, out var outcome))
            return Result.Failure($"Invalid outcome: {request.Outcome}");

        evaluation.Complete(outcome, request.Score, request.ApprovedAmount, request.Reason);
        await repository.SaveAsync(evaluation, cancellationToken);

        var domainEvent = evaluation.DomainEvents
            .OfType<EvaluationService.Domain.Events.EvaluationCompleted>()
            .Single();

        await publisher.Publish(new EvaluationCompletedIntegrationEvent(
            domainEvent.EvaluationId, domainEvent.ApplicationId,
            domainEvent.Outcome, domainEvent.Score, domainEvent.ApprovedAmount,
            domainEvent.Reason, domainEvent.CompletedAt), cancellationToken);

        return Result.Success();
    }
}
```

- [ ] **Step 8: Run tests — expect PASS**

```bash
dotnet test tests/EvaluationService.Tests -v minimal
```
Expected: `3 passed, 0 failed`

- [ ] **Step 9: Implement infrastructure, API, migration, Dockerfile**

Follow exact same pattern as StartupRegistryService/Task 5 steps 10–13, substituting:
- `StartupDbContext` → `EvaluationDbContext`
- `IStartupRepository` → `IEvaluationRepository`  
- Table name: `evaluation_cases`
- Columns: `application_id`, `outcome` (string), `score` (decimal 5,2), `approved_amount`, `rejection_reason`, `created_at`, `completed_at`

EvaluationDbContext model:
```csharp
modelBuilder.Entity<EvaluationCase>(b =>
{
    b.ToTable("evaluation_cases");
    b.HasKey(e => e.Id);
    b.Property(e => e.Id).ValueGeneratedNever();
    b.Property(e => e.ApplicationId).HasColumnName("application_id");
    b.Property(e => e.Outcome).HasColumnName("outcome")
        .HasConversion<string>().HasMaxLength(50);
    b.Property(e => e.Score).HasColumnName("score").HasPrecision(5, 2);
    b.Property(e => e.ApprovedAmount).HasColumnName("approved_amount").HasPrecision(15, 2);
    b.Property(e => e.RejectionReason).HasColumnName("rejection_reason");
    b.Property(e => e.CreatedAt).HasColumnName("created_at");
    b.Property(e => e.CompletedAt).HasColumnName("completed_at");
    b.Ignore(e => e.DomainEvents);
    b.Ignore(e => e.Version);
});
```

- [ ] **Step 10: Run all tests**

```bash
dotnet test --no-build -v minimal
```
Expected: all test projects pass.

- [ ] **Step 11: Commit**
