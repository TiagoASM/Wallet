namespace Wallet.Fraud.Domain.Decisions;

public enum FraudOutcome
{
    /// <summary>Low risk: the transfer is settled.</summary>
    Approved,

    /// <summary>Medium risk: the hold stays until an analyst approves or rejects it.</summary>
    Review,

    /// <summary>High risk: the hold is released and the transfer does not happen.</summary>
    Rejected,
}
