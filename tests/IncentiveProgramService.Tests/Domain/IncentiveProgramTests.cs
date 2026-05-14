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
