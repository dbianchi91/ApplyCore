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
