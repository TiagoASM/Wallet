namespace Wallet.Fraud.Domain.Decisions;

/// <summary>What is known about a transfer when it is scored. The counters come from Redis.</summary>
/// <param name="Amount">The transfer amount.</param>
/// <param name="TransfersInWindow">Transfers by the same user in the velocity window, this one and rejected ones included.</param>
/// <param name="ApprovedToday">What the user already had approved today, in the same currency, without this transfer.</param>
/// <param name="IsNewBeneficiary">The user never had a transfer to this destination approved.</param>
public sealed record RiskSignals(decimal Amount, int TransfersInWindow, decimal ApprovedToday, bool IsNewBeneficiary);
