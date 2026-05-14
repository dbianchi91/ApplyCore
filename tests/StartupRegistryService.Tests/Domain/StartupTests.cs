using FluentAssertions;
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
