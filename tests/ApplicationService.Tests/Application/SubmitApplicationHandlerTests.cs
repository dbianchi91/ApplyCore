using ApplicationService.Application.Abstractions;
using ApplicationService.Application.Commands.SubmitApplication;
using ApplicationService.Contracts;
using FluentAssertions;
using MassTransit;
using NSubstitute;
using SharedKernel.Observability;

namespace ApplicationService.Tests.Application;

public class SubmitApplicationHandlerTests : IDisposable
{
    private readonly IApplicationRepository _repository = Substitute.For<IApplicationRepository>();
    private readonly IPublishEndpoint _publisher = Substitute.For<IPublishEndpoint>();
    private readonly BusinessMetrics _metrics = new();

    [Fact]
    public async Task Handle_ValidCommand_SavesAndPublishes()
    {
        var handler = new SubmitApplicationHandler(_repository, _publisher, _metrics);
        var command = new SubmitApplicationCommand(
            Guid.NewGuid(), Guid.NewGuid(), 50_000m, "We innovate.");

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeEmpty();
        await _repository.Received(1).SaveAsync(Arg.Any<ApplicationService.Domain.Aggregates.Application>(), Arg.Any<CancellationToken>());
        await _publisher.Received(1).Publish(Arg.Any<ApplicationSubmittedIntegrationEvent>(), Arg.Any<CancellationToken>());
    }

    public void Dispose() => _metrics.Dispose();
}
