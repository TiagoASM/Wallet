namespace Wallet.Payments.Domain.Transfers;

/// <summary>Payments' own copy of Fraud's verdicts: services never share domain types.</summary>
public enum FraudOutcome
{
    Approved,
    Review,
    Rejected,
}
