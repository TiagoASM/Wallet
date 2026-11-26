namespace Wallet.Ledger.Application.Accounts.OpenAccount;

/// <summary>Opens a customer account for the current user. Currency defaults to EUR.</summary>
public sealed record OpenAccountCommand(string? Currency);
