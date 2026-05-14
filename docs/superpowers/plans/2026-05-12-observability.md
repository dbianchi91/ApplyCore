# Observability Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Introduce OpenTelemetry as the unified standard for distributed tracing, structured metrics (technical + business), and log export across all 8 entry points (ApiGateway + 7 microservices), with Aspire Dashboard for local dev and Azure Monitor for production.

**Architecture:** SharedKernel provides `ObservabilityExtensions` (tracing/metrics via OTel SDK) and `BusinessMetrics` (custom instruments for validation errors and workflow phases). Each service's `Program.cs` wires OTel via `AddObservability()` + enriches Serilog with the OTLP log sink. The Aspire Dashboard container in docker-compose receives all three signals locally.

**Tech Stack:** OpenTelemetry .NET 1.10.0, Serilog.Sinks.OpenTelemetry 4.1.0, Azure.Monitor.OpenTelemetry.Exporter 1.3.0, .NET 9 `System.Diagnostics.Metrics` for custom instruments, Aspire Dashboard 9.0 for local dev.

---

## File Map

**New files:**
- `src/SharedKernel/Observability/ObservabilityOptions.cs` — config POCO (OTLP endpoint, service version, Azure Monitor connection string)
- `src/SharedKernel/Observability/CorrelationIdMiddleware.cs` — replaces inline middleware in all 8 `Program.cs`; propagates `X-Correlation-ID` to OTel Activity baggage
- `src/SharedKernel/Observability/BusinessMetrics.cs` — `Meter` + instruments: validation errors counter, application completion histogram, workflow phase failures counter
- `src/SharedKernel/Observability/ObservabilityExtensions.cs` — `AddObservability(IServiceCollection, IConfiguration, string)` wiring OTel tracing + metrics; `UseCorrelationId(IApplicationBuilder)`
- `tests/SharedKernel.Tests/Observability/CorrelationIdMiddlewareTests.cs`
- `tests/SharedKernel.Tests/Observability/BusinessMetricsTests.cs`

**Modified files:**
- `src/SharedKernel/SharedKernel.csproj` — add OTel + Azure Monitor packages
- `tests/SharedKernel.Tests/SharedKernel.Tests.csproj` — add `Microsoft.AspNetCore.TestHost`
- `src/ApiGateway/ApiGateway.csproj` + `Program.cs` + `appsettings.json`
- `src/Services/IdentityService/Api/Api.csproj` + `Program.cs` + `appsettings.json`
- `src/Services/StartupRegistryService/Api/Api.csproj` + `Program.cs` + `appsettings.json`
- `src/Services/IncentiveProgramService/Api/Api.csproj` + `Program.cs` + `appsettings.json`
- `src/Services/ApplicationService/Api/Api.csproj` + `Program.cs` + `appsettings.json`
- `src/Services/EvaluationService/Api/Api.csproj` + `Program.cs` + `appsettings.json`
- `src/Services/DisbursementService/Api/Api.csproj` + `Program.cs` + `appsettings.json`
- `src/Services/NotificationService/Api/Api.csproj` + `Program.cs` + `appsettings.json`
- `src/Services/IdentityService/Application/Behaviors/ValidationBehavior.cs` + test
- `src/Services/StartupRegistryService/Application/Behaviors/ValidationBehavior.cs` + test
- `src/Services/IncentiveProgramService/Application/Behaviors/ValidationBehavior.cs` + test
- `src/Services/EvaluationService/Application/Behaviors/ValidationBehavior.cs` + test
- `src/Services/ApplicationService/Application/Behaviors/ValidationBehavior.cs` + test
- `docker-compose.yml` — add Aspire Dashboard + OTel env vars for all services

---

## Task 1: Add OTel packages to SharedKernel

**Files:**
- Modify: `src/SharedKernel/SharedKernel.csproj`

- [ ] **Step 1: Edit SharedKernel.csproj**

Replace the entire `<ItemGroup>` containing `MediatR`:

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
    <PackageReference Include="OpenTelemetry.Extensions.Hosting" Version="1.10.0" />
    <PackageReference Include="OpenTelemetry.Instrumentation.AspNetCore" Version="1.10.0" />
    <PackageReference Include="OpenTelemetry.Instrumentation.Http" Version="1.10.0" />
    <PackageReference Include="OpenTelemetry.Instrumentation.EntityFrameworkCore" Version="1.0.0-beta.12" />
    <PackageReference Include="OpenTelemetry.Instrumentation.Runtime" Version="1.10.0" />
    <PackageReference Include="OpenTelemetry.Exporter.OpenTelemetryProtocol" Version="1.10.0" />
    <PackageReference Include="Azure.Monitor.OpenTelemetry.Exporter" Version="1.3.0" />
  </ItemGroup>
</Project>
```

- [ ] **Step 2: Restore packages**

Run: `dotnet restore src/SharedKernel/SharedKernel.csproj`

Expected: `Restore succeeded.` (no errors; beta package for EF Core instrumentation is normal)

---

## Task 2: Create ObservabilityOptions

**Files:**
- Create: `src/SharedKernel/Observability/ObservabilityOptions.cs`

- [ ] **Step 1: Create the file**

```csharp
namespace SharedKernel.Observability;

public sealed class ObservabilityOptions
{
    // OTLP HTTP/protobuf endpoint — Aspire Dashboard listens on 18890 by default
    public string OtlpEndpoint { get; init; } = "http://localhost:18890";
    public string ServiceVersion { get; init; } = "1.0.0";
    // Leave empty to disable Azure Monitor export
    public string AzureMonitorConnectionString { get; init; } = string.Empty;
}
```

- [ ] **Step 2: Build SharedKernel**

Run: `dotnet build src/SharedKernel/SharedKernel.csproj`

Expected: `Build succeeded.`

---

## Task 3: Create CorrelationIdMiddleware + tests

**Files:**
- Create: `src/SharedKernel/Observability/CorrelationIdMiddleware.cs`
- Modify: `tests/SharedKernel.Tests/SharedKernel.Tests.csproj`
- Create: `tests/SharedKernel.Tests/Observability/CorrelationIdMiddlewareTests.cs`

- [ ] **Step 1: Write the failing test first**

Add `Microsoft.AspNetCore.TestHost` to the test project. Edit `tests/SharedKernel.Tests/SharedKernel.Tests.csproj`:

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
    <PackageReference Include="Microsoft.AspNetCore.TestHost" Version="9.0.0" />
    <ProjectReference Include="..\..\src\SharedKernel\SharedKernel.csproj" />
  </ItemGroup>
  <ItemGroup>
    <Using Include="Xunit" />
  </ItemGroup>
</Project>
```

Run: `dotnet restore tests/SharedKernel.Tests/SharedKernel.Tests.csproj`

- [ ] **Step 2: Write the tests**

Create `tests/SharedKernel.Tests/Observability/CorrelationIdMiddlewareTests.cs`:

```csharp
using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using SharedKernel.Observability;
using FluentAssertions;

namespace SharedKernel.Tests.Observability;

public sealed class CorrelationIdMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_WithNoCorrelationIdHeader_GeneratesNewGuid()
    {
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);
        var ctx = new DefaultHttpContext();

        await middleware.InvokeAsync(ctx);

        ctx.Response.Headers.ContainsKey("X-Correlation-ID").Should().BeTrue();
        Guid.TryParse(ctx.Response.Headers["X-Correlation-ID"], out _).Should().BeTrue();
    }

    [Fact]
    public async Task InvokeAsync_WithExistingCorrelationIdHeader_PropagatesIt()
    {
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);
        var ctx = new DefaultHttpContext();
        ctx.Request.Headers["X-Correlation-ID"] = "my-trace-id";

        await middleware.InvokeAsync(ctx);

        ctx.Response.Headers["X-Correlation-ID"].ToString().Should().Be("my-trace-id");
    }

    [Fact]
    public async Task InvokeAsync_WithActiveActivity_TagsCorrelationId()
    {
        using var activitySource = new ActivitySource("test");
        using var listener = new ActivityListener
        {
            ShouldListenTo = _ => true,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData
        };
        ActivitySource.AddActivityListener(listener);

        using var activity = activitySource.StartActivity("test-span");
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);
        var ctx = new DefaultHttpContext();
        ctx.Request.Headers["X-Correlation-ID"] = "trace-abc";

        await middleware.InvokeAsync(ctx);

        activity!.GetTagItem("correlation.id").Should().Be("trace-abc");
    }
}
```

- [ ] **Step 3: Run tests — expect FAIL (type not found)**

Run: `dotnet test tests/SharedKernel.Tests/ --filter "FullyQualifiedName~CorrelationIdMiddlewareTests" --no-build 2>&1 | head -20`

Expected: compilation error — `CorrelationIdMiddleware` does not exist yet.

- [ ] **Step 4: Implement CorrelationIdMiddleware**

Create `src/SharedKernel/Observability/CorrelationIdMiddleware.cs`:

```csharp
using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Serilog.Context;

namespace SharedKernel.Observability;

public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    private const string Header = "X-Correlation-ID";

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers[Header].FirstOrDefault()
            ?? Guid.NewGuid().ToString();

        context.Response.Headers[Header] = correlationId;

        var activity = Activity.Current;
        if (activity is not null)
        {
            activity.SetTag("correlation.id", correlationId);
            activity.SetBaggage("correlation.id", correlationId);
        }

        using (LogContext.PushProperty("CorrelationId", correlationId))
            await next(context);
    }
}
```

Note: `Serilog.Context.LogContext` requires `Serilog` to be a transitive dependency. SharedKernel does not add Serilog directly — it will be available at runtime since all Api projects depend on Serilog. Add `Serilog` as a package reference to SharedKernel to make this compile:

Edit `src/SharedKernel/SharedKernel.csproj` — add inside `<ItemGroup>`:

```xml
<PackageReference Include="Serilog" Version="4.2.0" />
```

- [ ] **Step 5: Run tests — expect PASS**

Run: `dotnet test tests/SharedKernel.Tests/ --filter "FullyQualifiedName~CorrelationIdMiddlewareTests"`

Expected: `3 passed, 0 failed`

---

## Task 4: Create BusinessMetrics + tests

**Files:**
- Create: `src/SharedKernel/Observability/BusinessMetrics.cs`
- Create: `tests/SharedKernel.Tests/Observability/BusinessMetricsTests.cs`

- [ ] **Step 1: Write failing tests**

Create `tests/SharedKernel.Tests/Observability/BusinessMetricsTests.cs`:

```csharp
using System.Diagnostics.Metrics;
using FluentAssertions;
using SharedKernel.Observability;

namespace SharedKernel.Tests.Observability;

public sealed class BusinessMetricsTests : IDisposable
{
    private readonly BusinessMetrics _metrics = new();

    [Fact]
    public void RecordValidationError_IncrementsCounter()
    {
        var recorded = new List<(long Value, KeyValuePair<string, object?>[] Tags)>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, l) =>
        {
            if (instrument.Meter.Name == BusinessMetrics.MeterName &&
                instrument.Name == "ApplyCore.validation.errors")
                l.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<long>((_, value, tags, _) =>
            recorded.Add((value, tags.ToArray())));
        listener.Start();

        _metrics.RecordValidationError("Email", "NotEmptyValidator");

        recorded.Should().ContainSingle();
        recorded[0].Value.Should().Be(1);
        recorded[0].Tags.Should().Contain(t => t.Key == "property.name" && (string)t.Value! == "Email");
        recorded[0].Tags.Should().Contain(t => t.Key == "error.code" && (string)t.Value! == "NotEmptyValidator");
    }

    [Fact]
    public void RecordApplicationCompletionDuration_RecordsHistogram()
    {
        var recorded = new List<double>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, l) =>
        {
            if (instrument.Meter.Name == BusinessMetrics.MeterName &&
                instrument.Name == "ApplyCore.application.completion.duration")
                l.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<double>((_, value, _, _) =>
            recorded.Add(value));
        listener.Start();

        _metrics.RecordApplicationCompletionDuration(4.5, "Submitted");

        recorded.Should().ContainSingle().Which.Should().Be(4.5);
    }

    [Fact]
    public void RecordWorkflowPhaseFailure_IncrementsCounter()
    {
        var recorded = new List<(long Value, KeyValuePair<string, object?>[] Tags)>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, l) =>
        {
            if (instrument.Meter.Name == BusinessMetrics.MeterName &&
                instrument.Name == "ApplyCore.workflow.phase.failures")
                l.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<long>((_, value, tags, _) =>
            recorded.Add((value, tags.ToArray())));
        listener.Start();

        _metrics.RecordWorkflowPhaseFailure("EvaluationPhase", "ScoreThresholdNotMet");

        recorded.Should().ContainSingle();
        recorded[0].Tags.Should().Contain(t => t.Key == "phase.name" && (string)t.Value! == "EvaluationPhase");
    }

    public void Dispose() => _metrics.Dispose();
}
```

- [ ] **Step 2: Run tests — expect FAIL (type not found)**

Run: `dotnet test tests/SharedKernel.Tests/ --filter "FullyQualifiedName~BusinessMetricsTests" --no-build 2>&1 | head -5`

Expected: compilation error.

- [ ] **Step 3: Implement BusinessMetrics**

Create `src/SharedKernel/Observability/BusinessMetrics.cs`:

```csharp
using System.Diagnostics.Metrics;

namespace SharedKernel.Observability;

public sealed class BusinessMetrics : IDisposable
{
    public const string MeterName = "ApplyCore";

    private readonly Meter _meter;
    private readonly Counter<long> _validationErrors;
    private readonly Histogram<double> _applicationCompletionDuration;
    private readonly Counter<long> _workflowPhaseFailures;

    public BusinessMetrics()
    {
        _meter = new Meter(MeterName, "1.0.0");

        _validationErrors = _meter.CreateCounter<long>(
            "ApplyCore.validation.errors",
            unit: "{error}",
            description: "Validation errors by FluentValidation property and error code");

        _applicationCompletionDuration = _meter.CreateHistogram<double>(
            "ApplyCore.application.completion.duration",
            unit: "s",
            description: "Seconds from application creation to final status");

        _workflowPhaseFailures = _meter.CreateCounter<long>(
            "ApplyCore.workflow.phase.failures",
            unit: "{failure}",
            description: "Workflow phase failures by phase name and reason");
    }

    public void RecordValidationError(string propertyName, string errorCode) =>
        _validationErrors.Add(1,
            new KeyValuePair<string, object?>("property.name", propertyName),
            new KeyValuePair<string, object?>("error.code", errorCode));

    public void RecordApplicationCompletionDuration(double seconds, string status) =>
        _applicationCompletionDuration.Record(seconds,
            new KeyValuePair<string, object?>("application.status", status));

    public void RecordWorkflowPhaseFailure(string phaseName, string failureReason) =>
        _workflowPhaseFailures.Add(1,
            new KeyValuePair<string, object?>("phase.name", phaseName),
            new KeyValuePair<string, object?>("failure.reason", failureReason));

    public void Dispose() => _meter.Dispose();
}
```

- [ ] **Step 4: Run tests — expect PASS**

Run: `dotnet test tests/SharedKernel.Tests/ --filter "FullyQualifiedName~BusinessMetricsTests"`

Expected: `3 passed, 0 failed`

---

## Task 5: Create ObservabilityExtensions

**Files:**
- Create: `src/SharedKernel/Observability/ObservabilityExtensions.cs`

- [ ] **Step 1: Create the file**

```csharp
using Azure.Monitor.OpenTelemetry.Exporter;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace SharedKernel.Observability;

public static class ObservabilityExtensions
{
    public static IServiceCollection AddObservability(
        this IServiceCollection services,
        IConfiguration configuration,
        string serviceName)
    {
        var options = configuration.GetSection("OpenTelemetry").Get<ObservabilityOptions>()
            ?? new ObservabilityOptions();

        var resourceBuilder = ResourceBuilder.CreateDefault()
            .AddService(serviceName, serviceVersion: options.ServiceVersion)
            .AddTelemetrySdk()
            .AddEnvironmentVariableDetector();

        services.AddOpenTelemetry()
            .WithTracing(tracing =>
            {
                tracing
                    .SetResourceBuilder(resourceBuilder)
                    .AddAspNetCoreInstrumentation(o =>
                    {
                        o.RecordException = true;
                        o.EnrichWithHttpRequest = (activity, request) =>
                        {
                            if (request.Headers.TryGetValue("X-Correlation-ID", out var id))
                                activity.SetTag("correlation.id", id.ToString());
                        };
                    })
                    .AddHttpClientInstrumentation(o => o.RecordException = true)
                    .AddEntityFrameworkCoreInstrumentation(o => o.SetDbStatementForText = false)
                    .AddSource("MassTransit")
                    .AddOtlpExporter(o =>
                    {
                        o.Endpoint = new Uri(options.OtlpEndpoint);
                        o.Protocol = OtlpExportProtocol.HttpProtobuf;
                    });

                if (!string.IsNullOrEmpty(options.AzureMonitorConnectionString))
                    tracing.AddAzureMonitorTraceExporter(o =>
                        o.ConnectionString = options.AzureMonitorConnectionString);
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .SetResourceBuilder(resourceBuilder)
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation()
                    .AddMeter(BusinessMetrics.MeterName)
                    .AddOtlpExporter(o =>
                    {
                        o.Endpoint = new Uri(options.OtlpEndpoint);
                        o.Protocol = OtlpExportProtocol.HttpProtobuf;
                    });

                if (!string.IsNullOrEmpty(options.AzureMonitorConnectionString))
                    metrics.AddAzureMonitorMetricExporter(o =>
                        o.ConnectionString = options.AzureMonitorConnectionString);
            });

        services.AddSingleton<BusinessMetrics>();

        return services;
    }

    public static IApplicationBuilder UseCorrelationId(this IApplicationBuilder app)
        => app.UseMiddleware<CorrelationIdMiddleware>();
}
```

- [ ] **Step 2: Build SharedKernel and verify**

Run: `dotnet build src/SharedKernel/SharedKernel.csproj`

Expected: `Build succeeded. 0 Error(s)`

- [ ] **Step 3: Run all SharedKernel tests**

Run: `dotnet test tests/SharedKernel.Tests/`

Expected: all existing + new tests pass.

---

## Task 6: Wire ApiGateway

**Files:**
- Modify: `src/ApiGateway/ApiGateway.csproj`
- Modify: `src/ApiGateway/Program.cs`
- Modify: `src/ApiGateway/appsettings.json`

- [ ] **Step 1: Add Serilog OTel sink package**

Edit `src/ApiGateway/ApiGateway.csproj` — add inside the `<ItemGroup>` with other package references:

```xml
<PackageReference Include="Serilog.Sinks.OpenTelemetry" Version="4.1.0" />
```

Run: `dotnet restore src/ApiGateway/ApiGateway.csproj`

- [ ] **Step 2: Add OpenTelemetry config to appsettings.json**

Edit `src/ApiGateway/appsettings.json`. The current file has `Jwt` and `Serilog` sections. Add the new section (preserve existing content):

```json
{
  "Jwt": {
    "Secret": "dev-jwt-secret-at-least-32-chars-long!!",
    "Issuer": "ApplyCore",
    "Audience": "ApplyCore-clients"
  },
  "Serilog": {
    "MinimumLevel": { "Default": "Information" }
  },
  "OpenTelemetry": {
    "OtlpEndpoint": "http://localhost:18890",
    "ServiceVersion": "1.0.0",
    "AzureMonitorConnectionString": ""
  }
}
```

- [ ] **Step 3: Update Program.cs**

Replace the full content of `src/ApiGateway/Program.cs`:

```csharp
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using Serilog;
using Serilog.Formatting.Json;
using Serilog.Sinks.OpenTelemetry;
using SharedKernel.Observability;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(new JsonFormatter())
    .CreateBootstrapLogger();

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) =>
{
    var otlpEndpoint = ctx.Configuration["OpenTelemetry:OtlpEndpoint"] ?? "http://localhost:18890";
    cfg.ReadFrom.Configuration(ctx.Configuration)
       .Enrich.FromLogContext()
       .Enrich.WithProperty("Service", "ApiGateway")
       .WriteTo.Console(new JsonFormatter())
       .WriteTo.OpenTelemetry(otel =>
       {
           otel.Endpoint = $"{otlpEndpoint}/v1/logs";
           otel.Protocol = OtlpProtocol.HttpProtobuf;
           otel.ResourceAttributes = new Dictionary<string, object>
           {
               ["service.name"] = "ApiGateway",
               ["service.version"] = ctx.Configuration["OpenTelemetry:ServiceVersion"] ?? "1.0.0"
           };
       });
});

builder.Configuration.AddJsonFile("ocelot.json", optional: false, reloadOnChange: true);

builder.Services.AddObservability(builder.Configuration, "ApiGateway");

builder.Services
    .AddAuthentication()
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

builder.Services.AddAuthorization();
builder.Services.AddOcelot();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseCorrelationId();
app.UseSerilogRequestLogging();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
await app.UseOcelot();
app.Run();
```

- [ ] **Step 4: Build ApiGateway**

Run: `dotnet build src/ApiGateway/ApiGateway.csproj`

Expected: `Build succeeded. 0 Error(s)`

---

## Task 7: Wire IdentityService

**Files:**
- Modify: `src/Services/IdentityService/Api/Api.csproj`
- Modify: `src/Services/IdentityService/Api/Program.cs`
- Modify: `src/Services/IdentityService/Api/appsettings.json`

- [ ] **Step 1: Add Serilog OTel sink to Api.csproj**

Read `src/Services/IdentityService/Api/Api.csproj`, then add inside the package references `<ItemGroup>`:

```xml
<PackageReference Include="Serilog.Sinks.OpenTelemetry" Version="4.1.0" />
```

Run: `dotnet restore src/Services/IdentityService/Api/Api.csproj`

- [ ] **Step 2: Update appsettings.json**

Edit `src/Services/IdentityService/Api/appsettings.json` — add `OpenTelemetry` section (preserve existing content):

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
  },
  "OpenTelemetry": {
    "OtlpEndpoint": "http://localhost:18890",
    "ServiceVersion": "1.0.0",
    "AzureMonitorConnectionString": ""
  }
}
```

- [ ] **Step 3: Replace Program.cs**

Replace the full content of `src/Services/IdentityService/Api/Program.cs`:

```csharp
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FluentValidation;
using HealthChecks.UI.Client;
using IdentityService.Application.Abstractions;
using IdentityService.Application.Behaviors;
using IdentityService.Application.Commands.Register;
using IdentityService.Infrastructure.Cache;
using IdentityService.Infrastructure.Persistence;
using IdentityService.Infrastructure.Security;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Formatting.Json;
using Serilog.Sinks.OpenTelemetry;
using SharedKernel.Observability;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(new JsonFormatter())
    .CreateBootstrapLogger();

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) =>
{
    var otlpEndpoint = ctx.Configuration["OpenTelemetry:OtlpEndpoint"] ?? "http://localhost:18890";
    cfg.ReadFrom.Configuration(ctx.Configuration)
       .Enrich.FromLogContext()
       .Enrich.WithProperty("Service", "IdentityService")
       .WriteTo.Console(new JsonFormatter())
       .WriteTo.OpenTelemetry(otel =>
       {
           otel.Endpoint = $"{otlpEndpoint}/v1/logs";
           otel.Protocol = OtlpProtocol.HttpProtobuf;
           otel.ResourceAttributes = new Dictionary<string, object>
           {
               ["service.name"] = "IdentityService",
               ["service.version"] = ctx.Configuration["OpenTelemetry:ServiceVersion"] ?? "1.0.0"
           };
       });
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddObservability(builder.Configuration, "IdentityService");

builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(RegisterUserCommand).Assembly));
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
builder.Services.AddValidatorsFromAssembly(typeof(RegisterUserCommand).Assembly);

builder.Services.AddDbContext<IdentityDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Database")));

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IPasswordHasher, BcryptPasswordHasher>();
builder.Services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
builder.Services.AddSingleton<ITokenBlacklist, TokenBlacklist>();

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
        opt.Events = new JwtBearerEvents
        {
            OnTokenValidated = async ctx =>
            {
                var jti = ctx.Principal?.FindFirstValue(JwtRegisteredClaimNames.Jti);
                if (jti is not null)
                {
                    var blacklist = ctx.HttpContext.RequestServices
                        .GetRequiredService<ITokenBlacklist>();
                    if (await blacklist.IsRevokedAsync(jti))
                        ctx.Fail("Token has been revoked.");
                }
            }
        };
    });

builder.Services.AddAuthorization();

builder.Services
    .AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("Database")!,
        name: "postgres", tags: ["ready"], timeout: TimeSpan.FromSeconds(5))
    .AddRedis(builder.Configuration.GetConnectionString("Redis")!,
        name: "redis", tags: ["ready"], timeout: TimeSpan.FromSeconds(5));

var app = builder.Build();

app.UseCorrelationId();
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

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

- [ ] **Step 4: Build IdentityService**

Run: `dotnet build src/Services/IdentityService/Api/Api.csproj`

Expected: `Build succeeded. 0 Error(s)`

---

## Task 8: Wire StartupRegistryService

**Files:**
- Modify: `src/Services/StartupRegistryService/Api/Api.csproj`
- Modify: `src/Services/StartupRegistryService/Api/Program.cs`
- Modify: `src/Services/StartupRegistryService/Api/appsettings.json`

- [ ] **Step 1: Read current Program.cs and Api.csproj**

Read both files first:
- `src/Services/StartupRegistryService/Api/Program.cs`
- `src/Services/StartupRegistryService/Api/Api.csproj`

- [ ] **Step 2: Add Serilog OTel sink to Api.csproj**

Add inside the package references `<ItemGroup>`:

```xml
<PackageReference Include="Serilog.Sinks.OpenTelemetry" Version="4.1.0" />
```

Run: `dotnet restore src/Services/StartupRegistryService/Api/Api.csproj`

- [ ] **Step 3: Update appsettings.json**

Add `OpenTelemetry` section (preserve existing content — include ConnectionStrings, Jwt, Serilog, RabbitMq):

```json
"OpenTelemetry": {
  "OtlpEndpoint": "http://localhost:18890",
  "ServiceVersion": "1.0.0",
  "AzureMonitorConnectionString": ""
}
```

- [ ] **Step 4: Update Program.cs — apply the same pattern**

In `Program.cs`:

1. Add using statements:
   ```csharp
   using Serilog.Sinks.OpenTelemetry;
   using SharedKernel.Observability;
   ```

2. Replace the `builder.Host.UseSerilog(...)` block with:
   ```csharp
   builder.Host.UseSerilog((ctx, cfg) =>
   {
       var otlpEndpoint = ctx.Configuration["OpenTelemetry:OtlpEndpoint"] ?? "http://localhost:18890";
       cfg.ReadFrom.Configuration(ctx.Configuration)
          .Enrich.FromLogContext()
          .Enrich.WithProperty("Service", "StartupRegistryService")
          .WriteTo.Console(new JsonFormatter())
          .WriteTo.OpenTelemetry(otel =>
          {
              otel.Endpoint = $"{otlpEndpoint}/v1/logs";
              otel.Protocol = OtlpProtocol.HttpProtobuf;
              otel.ResourceAttributes = new Dictionary<string, object>
              {
                  ["service.name"] = "StartupRegistryService",
                  ["service.version"] = ctx.Configuration["OpenTelemetry:ServiceVersion"] ?? "1.0.0"
              };
          });
   });
   ```

3. After `builder.Services.AddControllers();`, add:
   ```csharp
   builder.Services.AddObservability(builder.Configuration, "StartupRegistryService");
   ```

4. Replace the inline correlation ID middleware (`app.Use(async (ctx, next) => { ... })`) with:
   ```csharp
   app.UseCorrelationId();
   ```

5. Add explicit timeouts to the health checks:
   ```csharp
   .AddNpgSql(..., timeout: TimeSpan.FromSeconds(5))
   .AddRedis(..., timeout: TimeSpan.FromSeconds(5))
   ```

- [ ] **Step 5: Build**

Run: `dotnet build src/Services/StartupRegistryService/Api/Api.csproj`

Expected: `Build succeeded. 0 Error(s)`

---

## Task 9: Wire IncentiveProgramService

**Files:**
- Modify: `src/Services/IncentiveProgramService/Api/Api.csproj`
- Modify: `src/Services/IncentiveProgramService/Api/Program.cs`
- Modify: `src/Services/IncentiveProgramService/Api/appsettings.json`

- [ ] **Step 1: Read current Program.cs and Api.csproj**

Read both files first:
- `src/Services/IncentiveProgramService/Api/Program.cs`
- `src/Services/IncentiveProgramService/Api/Api.csproj`

- [ ] **Step 2: Add Serilog OTel sink to Api.csproj**

Add inside the package references `<ItemGroup>`:

```xml
<PackageReference Include="Serilog.Sinks.OpenTelemetry" Version="4.1.0" />
```

Run: `dotnet restore src/Services/IncentiveProgramService/Api/Api.csproj`

- [ ] **Step 3: Update appsettings.json**

Add (preserve existing content):

```json
"OpenTelemetry": {
  "OtlpEndpoint": "http://localhost:18890",
  "ServiceVersion": "1.0.0",
  "AzureMonitorConnectionString": ""
}
```

- [ ] **Step 4: Update Program.cs — same pattern as Task 8 Step 4**

Apply identically, replacing `"StartupRegistryService"` with `"IncentiveProgramService"` everywhere.

- [ ] **Step 5: Build**

Run: `dotnet build src/Services/IncentiveProgramService/Api/Api.csproj`

Expected: `Build succeeded. 0 Error(s)`

---

## Task 10: Wire ApplicationService

**Files:**
- Modify: `src/Services/ApplicationService/Api/Api.csproj`
- Modify: `src/Services/ApplicationService/Api/Program.cs`
- Modify: `src/Services/ApplicationService/Api/appsettings.json`

- [ ] **Step 1: Add Serilog OTel sink to Api.csproj**

Add inside the package references `<ItemGroup>`:

```xml
<PackageReference Include="Serilog.Sinks.OpenTelemetry" Version="4.1.0" />
```

Run: `dotnet restore src/Services/ApplicationService/Api/Api.csproj`

- [ ] **Step 2: Update appsettings.json**

Edit `src/Services/ApplicationService/Api/appsettings.json` — add `OpenTelemetry` section (preserve existing content — ConnectionStrings.Database, ConnectionStrings.MongoDb, Jwt, Serilog, RabbitMq, MongoDb sections):

```json
"OpenTelemetry": {
  "OtlpEndpoint": "http://localhost:18890",
  "ServiceVersion": "1.0.0",
  "AzureMonitorConnectionString": ""
}
```

- [ ] **Step 3: Replace full Program.cs**

Replace `src/Services/ApplicationService/Api/Program.cs`:

```csharp
using System.Text;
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
using Serilog.Sinks.OpenTelemetry;
using MediatR;
using ApplicationService.Application.Abstractions;
using ApplicationService.Application.Behaviors;
using ApplicationService.Application.Commands.SubmitApplication;
using ApplicationService.Application.Consumers;
using ApplicationService.Infrastructure.EventStore;
using ApplicationService.Infrastructure.Persistence;
using SharedKernel.Infrastructure;
using SharedKernel.Observability;

Log.Logger = new LoggerConfiguration().WriteTo.Console(new JsonFormatter()).CreateBootstrapLogger();

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) =>
{
    var otlpEndpoint = ctx.Configuration["OpenTelemetry:OtlpEndpoint"] ?? "http://localhost:18890";
    cfg.ReadFrom.Configuration(ctx.Configuration)
       .Enrich.FromLogContext()
       .Enrich.WithProperty("Service", "ApplicationService")
       .WriteTo.Console(new JsonFormatter())
       .WriteTo.OpenTelemetry(otel =>
       {
           otel.Endpoint = $"{otlpEndpoint}/v1/logs";
           otel.Protocol = OtlpProtocol.HttpProtobuf;
           otel.ResourceAttributes = new Dictionary<string, object>
           {
               ["service.name"] = "ApplicationService",
               ["service.version"] = ctx.Configuration["OpenTelemetry:ServiceVersion"] ?? "1.0.0"
           };
       });
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddObservability(builder.Configuration, "ApplicationService");

builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(SubmitApplicationCommand).Assembly));
builder.Services.AddValidatorsFromAssembly(typeof(SubmitApplicationCommand).Assembly);
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

builder.Services.AddSingleton<IMongoClient>(_ =>
    new MongoClient(builder.Configuration.GetConnectionString("MongoDb")));
builder.Services.AddSingleton<IMongoDatabase>(sp =>
    sp.GetRequiredService<IMongoClient>().GetDatabase(
        builder.Configuration["MongoDb:Database"] ?? "application_service"));
builder.Services.AddSingleton<IEventStore, MongoEventStore>();

builder.Services.AddDbContext<ApplicationReadDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Database")));

builder.Services.AddScoped<IApplicationRepository, ApplicationReadRepository>();
builder.Services.AddScoped<IApplicationReadRepository, ApplicationReadRepository>();

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<EvaluationCompletedConsumer>();
    x.AddConsumer<DisbursementResultConsumer>();

    x.UsingRabbitMq((ctx, cfg) =>
    {
        cfg.Host(builder.Configuration["RabbitMq:Host"], builder.Configuration["RabbitMq:VHost"], h =>
        {
            h.Username(builder.Configuration["RabbitMq:User"]!);
            h.Password(builder.Configuration["RabbitMq:Password"]!);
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
    .AddNpgSql(builder.Configuration.GetConnectionString("Database")!,
        name: "postgres", tags: ["ready"], timeout: TimeSpan.FromSeconds(5))
    .AddMongoDb(sp => sp.GetRequiredService<IMongoClient>(),
        name: "mongodb", tags: ["ready"], timeout: TimeSpan.FromSeconds(5));

var app = builder.Build();

app.UseCorrelationId();
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }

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
    await scope.ServiceProvider.GetRequiredService<ApplicationReadDbContext>().Database.MigrateAsync();

var eventStore = app.Services.GetRequiredService<IEventStore>();
if (eventStore is MongoEventStore mongoEventStore)
    await mongoEventStore.EnsureIndexesAsync();

app.Run();
```

- [ ] **Step 4: Build**

Run: `dotnet build src/Services/ApplicationService/Api/Api.csproj`

Expected: `Build succeeded. 0 Error(s)`

---

## Task 11: Wire EvaluationService

**Files:**
- Modify: `src/Services/EvaluationService/Api/Api.csproj`
- Modify: `src/Services/EvaluationService/Api/Program.cs`
- Modify: `src/Services/EvaluationService/Api/appsettings.json`

- [ ] **Step 1: Read current Program.cs and Api.csproj**

Read both files:
- `src/Services/EvaluationService/Api/Program.cs`
- `src/Services/EvaluationService/Api/Api.csproj`

- [ ] **Step 2: Add Serilog OTel sink to Api.csproj**

```xml
<PackageReference Include="Serilog.Sinks.OpenTelemetry" Version="4.1.0" />
```

Run: `dotnet restore src/Services/EvaluationService/Api/Api.csproj`

- [ ] **Step 3: Update appsettings.json**

Add (preserve existing content):

```json
"OpenTelemetry": {
  "OtlpEndpoint": "http://localhost:18890",
  "ServiceVersion": "1.0.0",
  "AzureMonitorConnectionString": ""
}
```

- [ ] **Step 4: Update Program.cs — same pattern as Task 8 Step 4**

Apply identically, replacing the service name with `"EvaluationService"` everywhere.

- [ ] **Step 5: Build**

Run: `dotnet build src/Services/EvaluationService/Api/Api.csproj`

Expected: `Build succeeded. 0 Error(s)`

---

## Task 12: Wire DisbursementService + NotificationService

**Files:**
- Modify: `src/Services/DisbursementService/Api/Api.csproj` + `Program.cs` + `appsettings.json`
- Modify: `src/Services/NotificationService/Api/Api.csproj` + `Program.cs` + `appsettings.json`

- [ ] **Step 1: Read current files**

Read both `Program.cs` files and both `Api.csproj` files.

- [ ] **Step 2: Add Serilog OTel sink to both Api.csproj files**

For each file, add:

```xml
<PackageReference Include="Serilog.Sinks.OpenTelemetry" Version="4.1.0" />
```

Run:
```
dotnet restore src/Services/DisbursementService/Api/Api.csproj
dotnet restore src/Services/NotificationService/Api/Api.csproj
```

- [ ] **Step 3: Update both appsettings.json files**

Add to each (preserve existing content):

```json
"OpenTelemetry": {
  "OtlpEndpoint": "http://localhost:18890",
  "ServiceVersion": "1.0.0",
  "AzureMonitorConnectionString": ""
}
```

- [ ] **Step 4: Update DisbursementService Program.cs**

Apply the same pattern as Task 8 Step 4, replacing service name with `"DisbursementService"`.

- [ ] **Step 5: Update NotificationService Program.cs**

Apply the same pattern as Task 8 Step 4, replacing service name with `"NotificationService"`.

- [ ] **Step 6: Build both**

Run:
```
dotnet build src/Services/DisbursementService/Api/Api.csproj
dotnet build src/Services/NotificationService/Api/Api.csproj
```

Expected: both succeed with 0 errors.

---

## Task 13: Instrument ValidationBehavior

Inject `BusinessMetrics` into all 5 `ValidationBehavior` implementations to record validation errors by property name and error code.

**Files:**
- Modify: `src/Services/IdentityService/Application/Behaviors/ValidationBehavior.cs`
- Modify: `src/Services/StartupRegistryService/Application/Behaviors/ValidationBehavior.cs`
- Modify: `src/Services/IncentiveProgramService/Application/Behaviors/ValidationBehavior.cs`
- Modify: `src/Services/EvaluationService/Application/Behaviors/ValidationBehavior.cs`
- Modify: `src/Services/ApplicationService/Application/Behaviors/ValidationBehavior.cs`
- Modify: `tests/IdentityService.Tests/` (update or add ValidationBehavior test)

The `Application` projects reference SharedKernel (transitively through domain), so `BusinessMetrics` is available.

- [ ] **Step 1: Write failing test (IdentityService as representative)**

Read `tests/IdentityService.Tests/` to see existing tests. Then add or update the validation behavior test:

Create `tests/IdentityService.Tests/Behaviors/ValidationBehaviorTests.cs`:

```csharp
using FluentAssertions;
using FluentValidation;
using IdentityService.Application.Behaviors;
using MediatR;
using SharedKernel.Application;
using SharedKernel.Observability;
using System.Diagnostics.Metrics;

namespace IdentityService.Tests.Behaviors;

public sealed class ValidationBehaviorTests
{
    private sealed class TestCommand : ICommand<Result> { public string Email { get; init; } = ""; }

    private sealed class TestCommandValidator : AbstractValidator<TestCommand>
    {
        public TestCommandValidator() => RuleFor(x => x.Email).NotEmpty().WithErrorCode("NotEmpty");
    }

    [Fact]
    public async Task Handle_WithInvalidRequest_RecordsValidationErrorMetric()
    {
        var recorded = new List<(long Value, KeyValuePair<string, object?>[] Tags)>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, l) =>
        {
            if (instrument.Meter.Name == BusinessMetrics.MeterName &&
                instrument.Name == "ApplyCore.validation.errors")
                l.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<long>((_, value, tags, _) =>
            recorded.Add((value, tags.ToArray())));
        listener.Start();

        using var metrics = new BusinessMetrics();
        var behavior = new ValidationBehavior<TestCommand, Result>(
            [new TestCommandValidator()], metrics);
        var command = new TestCommand { Email = "" };

        var result = await behavior.Handle(command, () => Task.FromResult(Result.Success()), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        recorded.Should().ContainSingle();
        recorded[0].Tags.Should().Contain(t => t.Key == "property.name" && (string)t.Value! == "Email");
    }

    [Fact]
    public async Task Handle_WithValidRequest_DoesNotRecordMetricAndCallsNext()
    {
        var recorded = new List<long>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, l) =>
        {
            if (instrument.Name == "ApplyCore.validation.errors")
                l.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<long>((_, value, _, _) => recorded.Add(value));
        listener.Start();

        using var metrics = new BusinessMetrics();
        var behavior = new ValidationBehavior<TestCommand, Result>(
            [new TestCommandValidator()], metrics);
        var command = new TestCommand { Email = "valid@test.com" };
        var nextCalled = false;

        await behavior.Handle(command, () => { nextCalled = true; return Task.FromResult(Result.Success()); }, CancellationToken.None);

        recorded.Should().BeEmpty();
        nextCalled.Should().BeTrue();
    }
}
```

Update `tests/IdentityService.Tests/IdentityService.Tests.csproj` — add SharedKernel reference if not already present:

```xml
<ProjectReference Include="..\..\src\SharedKernel\SharedKernel.csproj" />
```

Run: `dotnet test tests/IdentityService.Tests/ --filter "FullyQualifiedName~ValidationBehaviorTests" --no-build 2>&1 | head -10`

Expected: compilation error (BusinessMetrics not yet injected).

- [ ] **Step 2: Update IdentityService ValidationBehavior**

Replace `src/Services/IdentityService/Application/Behaviors/ValidationBehavior.cs`:

```csharp
using FluentValidation;
using MediatR;
using SharedKernel.Application;
using SharedKernel.Observability;

namespace IdentityService.Application.Behaviors;

public sealed class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators,
    BusinessMetrics metrics)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : Result
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!validators.Any())
            return await next();

        var context = new ValidationContext<TRequest>(request);
        var failures = validators
            .Select(v => v.Validate(context))
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .ToList();

        if (failures.Count != 0)
        {
            foreach (var failure in failures)
                metrics.RecordValidationError(failure.PropertyName, failure.ErrorCode);

            var errors = string.Join("; ", failures.Select(f => f.ErrorMessage));

            if (typeof(TResponse) == typeof(Result))
                return (TResponse)(object)Result.Failure(errors);

            var genericMethod = typeof(Result).GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                .First(m => m.Name == nameof(Result.Failure) && m.IsGenericMethod)
                .MakeGenericMethod(typeof(TResponse).GetGenericArguments()[0]);
            return (TResponse)genericMethod.Invoke(null, [errors])!;
        }

        return await next();
    }
}
```

- [ ] **Step 3: Run test — expect PASS**

Run: `dotnet test tests/IdentityService.Tests/ --filter "FullyQualifiedName~ValidationBehaviorTests"`

Expected: `2 passed, 0 failed`

- [ ] **Step 4: Apply same change to remaining 4 services**

Repeat Step 2 for:
- `src/Services/StartupRegistryService/Application/Behaviors/ValidationBehavior.cs` — change namespace to `StartupRegistryService.Application.Behaviors`
- `src/Services/IncentiveProgramService/Application/Behaviors/ValidationBehavior.cs` — namespace `IncentiveProgramService.Application.Behaviors`
- `src/Services/EvaluationService/Application/Behaviors/ValidationBehavior.cs` — namespace `EvaluationService.Application.Behaviors`
- `src/Services/ApplicationService/Application/Behaviors/ValidationBehavior.cs` — namespace `ApplicationService.Application.Behaviors`

The body is identical for all five. Only the namespace changes.

- [ ] **Step 5: Build all 5 Application projects**

Run:
```
dotnet build src/Services/IdentityService/Application/Application.csproj
dotnet build src/Services/StartupRegistryService/Application/Application.csproj
dotnet build src/Services/IncentiveProgramService/Application/Application.csproj
dotnet build src/Services/EvaluationService/Application/Application.csproj
dotnet build src/Services/ApplicationService/Application/Application.csproj
```

Expected: all `Build succeeded. 0 Error(s)`

---

## Task 14: Instrument ApplicationService Workflow Phases

Record application completion duration and workflow phase failures from ApplicationService command handlers and event consumers.

**Files:**
- Read: `src/Services/ApplicationService/Application/Commands/SubmitApplication/SubmitApplicationCommandHandler.cs`
- Read: `src/Services/ApplicationService/Application/Consumers/EvaluationCompletedConsumer.cs`
- Modify: above two files

- [ ] **Step 1: Read the handler and consumer**

Read both files to understand their current structure, return types, and what triggers completion.

- [ ] **Step 2: Write failing test for ApplicationService workflow metrics**

Create `tests/ApplicationService.Tests/Metrics/WorkflowMetricsTests.cs`:

```csharp
using System.Diagnostics.Metrics;
using FluentAssertions;
using SharedKernel.Observability;

namespace ApplicationService.Tests.Metrics;

public sealed class WorkflowMetricsTests : IDisposable
{
    private readonly BusinessMetrics _metrics = new();

    [Fact]
    public void RecordApplicationCompletionDuration_EmitsHistogramWithStatusTag()
    {
        var recorded = new List<(double Value, string Status)>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, l) =>
        {
            if (instrument.Name == "ApplyCore.application.completion.duration")
                l.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<double>((_, value, tags, _) =>
        {
            var status = tags.FirstOrDefault(t => t.Key == "application.status").Value as string ?? "";
            recorded.Add((value, status));
        });
        listener.Start();

        _metrics.RecordApplicationCompletionDuration(12.5, "Approved");

        recorded.Should().ContainSingle().Which.Should().Be((12.5, "Approved"));
    }

    [Fact]
    public void RecordWorkflowPhaseFailure_EmitsCounterWithPhaseName()
    {
        var recorded = new List<string>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, l) =>
        {
            if (instrument.Name == "ApplyCore.workflow.phase.failures")
                l.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<long>((_, _, tags, _) =>
        {
            var phase = tags.FirstOrDefault(t => t.Key == "phase.name").Value as string ?? "";
            recorded.Add(phase);
        });
        listener.Start();

        _metrics.RecordWorkflowPhaseFailure("EvaluationPhase", "ScoreThresholdNotMet");

        recorded.Should().ContainSingle().Which.Should().Be("EvaluationPhase");
    }

    public void Dispose() => _metrics.Dispose();
}
```

Update `tests/ApplicationService.Tests/ApplicationService.Tests.csproj` — add SharedKernel reference:

```xml
<ProjectReference Include="..\..\src\SharedKernel\SharedKernel.csproj" />
```

Run: `dotnet test tests/ApplicationService.Tests/ --filter "FullyQualifiedName~WorkflowMetricsTests"`

Expected: `2 passed` (these tests only use BusinessMetrics directly, so they pass immediately).

- [ ] **Step 3: Instrument SubmitApplicationCommandHandler**

After reading the handler file, inject `BusinessMetrics` and record completion duration:

In the handler constructor, add `BusinessMetrics metrics` parameter.

In the `Handle` method, after successfully persisting the application, record:
```csharp
// Record from application creation time to submission
metrics.RecordApplicationCompletionDuration(
    (DateTime.UtcNow - command.SubmittedAt).TotalSeconds,
    "Submitted");
```

If `SubmittedAt` is not on the command, use `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()` as a start sentinel at the top of `Handle` and compute elapsed at the end.

Exact change depends on current handler structure — read it first (Step 1), then apply minimally.

- [ ] **Step 4: Instrument EvaluationCompletedConsumer**

After reading the consumer file, inject `BusinessMetrics` and record phase failures when evaluation result is negative:

```csharp
// Example: after processing evaluation result
if (!evaluationResult.Approved)
    metrics.RecordWorkflowPhaseFailure("EvaluationPhase", evaluationResult.FailureReason ?? "Unknown");
```

Exact change depends on consumer structure — read it first (Step 1), then apply minimally.

- [ ] **Step 5: Build ApplicationService**

Run: `dotnet build src/Services/ApplicationService/Api/Api.csproj`

Expected: `Build succeeded. 0 Error(s)`

---

## Task 15: Add Aspire Dashboard to docker-compose

**Files:**
- Modify: `docker-compose.yml`

- [ ] **Step 1: Add Aspire Dashboard service**

Add the `aspire-dashboard` service block to `docker-compose.yml` — insert after the `rabbitmq` block and before `identity-service`:

```yaml
  aspire-dashboard:
    image: mcr.microsoft.com/dotnet/aspire-dashboard:9.0
    restart: unless-stopped
    ports:
      - "127.0.0.1:18888:18888"
      - "127.0.0.1:18890:18890"
    environment:
      DOTNET_DASHBOARD_UNSECURED_ALLOW_ANONYMOUS: "true"
```

- [ ] **Step 2: Add OTel environment variables to each service**

For every service block (identity-service, api-gateway, startup-registry-service, incentive-program-service, application-service, evaluation-service) add under `environment:`:

```yaml
      - OpenTelemetry__OtlpEndpoint=http://aspire-dashboard:18890
      - OpenTelemetry__ServiceVersion=1.0.0
```

Also add `aspire-dashboard` to each service's `depends_on`:

```yaml
    depends_on:
      aspire-dashboard:
        condition: service_started
      # ... existing depends_on entries
```

- [ ] **Step 3: Validate docker-compose syntax**

Run: `docker compose config --quiet`

Expected: no output (valid YAML, no errors).

- [ ] **Step 4: Verify Aspire Dashboard starts**

Run: `docker compose up aspire-dashboard -d`

Expected: container starts. Open `http://localhost:18888` in a browser — Aspire Dashboard UI should be visible (empty state).

Run: `docker compose down aspire-dashboard`

---

## Self-Review Against Spec

### Spec Coverage Check

| Requirement | Covered in |
|---|---|
| OpenTelemetry as unified standard | Task 1 + 5 (OTel SDK wiring) |
| Correlation ID + trace context propagation | Task 3 (CorrelationIdMiddleware — OTel baggage) |
| Structured JSON logging | Tasks 6-12 (Serilog OTel sink on all services) |
| Technical metrics (latency, errors, throughput) | Task 5 (AspNetCore + Runtime instrumentation — auto) |
| Business metrics — validation errors by type | Task 13 (ValidationBehavior instrumentation) |
| Business metrics — application completion time | Task 14 (SubmitApplicationCommandHandler) |
| Business metrics — workflow phase failure rate | Task 14 (EvaluationCompletedConsumer) |
| Health checks with controlled timeouts | Tasks 7-12 (`timeout: TimeSpan.FromSeconds(5)` on all checks) |
| Azure Monitor integration | Task 5 (conditional `AddAzureMonitorTraceExporter`) |
| Centralized local monitoring | Task 15 (Aspire Dashboard) |

### Placeholder Scan

No TBDs remain except Task 14 Steps 3-4 which explicitly require reading the handler/consumer first (justified: their exact current code is unknown to this plan). Those steps provide specific instrumentation code and instructions.

### Type Consistency

- `BusinessMetrics.MeterName` used in Tasks 4, 5, 13, 14 — consistent.
- `BusinessMetrics.RecordValidationError(string propertyName, string errorCode)` — consistent across Tasks 4 and 13.
- `BusinessMetrics.RecordWorkflowPhaseFailure(string phaseName, string reason)` — consistent across Tasks 4 and 14.
- `CorrelationIdMiddleware` — created in Task 3, referenced in Task 5 (`UseCorrelationId()`), used in Tasks 6-12.
- `ObservabilityOptions.OtlpEndpoint` — defined in Task 2, read in Task 5, configured in Tasks 6-12 (appsettings).
- `OtlpProtocol.HttpProtobuf` from `Serilog.Sinks.OpenTelemetry` — used in Tasks 6-12 Program.cs files.
- `OtlpExportProtocol.HttpProtobuf` from `OpenTelemetry.Exporter` — used in Task 5 ObservabilityExtensions.
