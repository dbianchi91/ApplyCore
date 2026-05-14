using FluentAssertions;
using IdentityService.Domain.Aggregates;
using IdentityService.Domain.Events;
using IdentityService.Domain.ValueObjects;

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
