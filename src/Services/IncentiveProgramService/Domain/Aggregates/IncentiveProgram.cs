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

    public void Close()
    {
        if (Status == ProgramStatus.Closed)
            throw new InvalidOperationException("Program is already closed.");
        Status = ProgramStatus.Closed;
    }

    public void Suspend()
    {
        if (Status != ProgramStatus.Open)
            throw new InvalidOperationException("Only open programs can be suspended.");
        Status = ProgramStatus.Suspended;
    }

    protected override void Apply(DomainEvent domainEvent) { }
}
