using FluentAssertions;
using MassTransit;
using NSubstitute;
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
