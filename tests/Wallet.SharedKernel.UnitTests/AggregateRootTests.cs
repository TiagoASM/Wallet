namespace Wallet.SharedKernel.UnitTests;

public class AggregateRootTests
{
    [Fact]
    public void Raise_RecordsTheDomainEvent()
    {
        var aggregate = new SampleAggregate(Guid.NewGuid());

        aggregate.DoSomething();

        var domainEvent = Assert.Single(aggregate.DomainEvents);
        Assert.Equal(new SomethingHappened(aggregate.Id), domainEvent);
    }

    [Fact]
    public void ClearDomainEvents_RemovesAllEvents()
    {
        var aggregate = new SampleAggregate(Guid.NewGuid());
        aggregate.DoSomething();

        aggregate.ClearDomainEvents();

        Assert.Empty(aggregate.DomainEvents);
    }

    private sealed record SomethingHappened(Guid AggregateId) : IDomainEvent;

    private sealed class SampleAggregate(Guid id) : AggregateRoot<Guid>(id)
    {
        public void DoSomething() => Raise(new SomethingHappened(Id));
    }
}
