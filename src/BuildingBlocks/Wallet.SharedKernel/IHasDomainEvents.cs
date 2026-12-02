namespace Wallet.SharedKernel;

/// <summary>Non-generic view of an aggregate's events, so persistence can collect them from any aggregate type.</summary>
public interface IHasDomainEvents
{
    IReadOnlyCollection<IDomainEvent> DomainEvents { get; }

    void ClearDomainEvents();
}
