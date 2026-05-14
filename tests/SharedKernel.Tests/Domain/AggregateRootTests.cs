using FluentAssertions;
using SharedKernel.Domain;

namespace SharedKernel.Tests.Domain;

public class AggregateRootTests
{
    private sealed class TestAggregate : AggregateRoot<Guid>
    {
        public TestAggregate() => Id = Guid.NewGuid();
        public void DoSomething() => RaiseDomainEvent(new TestEvent());
        protected override void Apply(DomainEvent domainEvent) { }
    }

    private sealed record TestEvent : DomainEvent;

    [Fact]
    public void RaiseDomainEvent_AddsEventToDomainEvents()
    {
        var aggregate = new TestAggregate();
        aggregate.DoSomething();
        aggregate.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<TestEvent>();
    }

    [Fact]
    public void RaiseDomainEvent_IncrementsVersion()
    {
        var aggregate = new TestAggregate();
        aggregate.DoSomething();
        aggregate.Version.Should().Be(1);
    }

    [Fact]
    public void ClearDomainEvents_EmptiesCollection()
    {
        var aggregate = new TestAggregate();
        aggregate.DoSomething();
        aggregate.ClearDomainEvents();
        aggregate.DomainEvents.Should().BeEmpty();
    }
}
