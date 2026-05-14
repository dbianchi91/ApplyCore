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
