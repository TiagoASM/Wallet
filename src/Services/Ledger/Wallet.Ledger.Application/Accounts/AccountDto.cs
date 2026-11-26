namespace Wallet.Ledger.Application.Accounts;

public sealed record AccountDto(
    Guid Id,
    string Type,
    string Currency,
    decimal Balance,
    decimal HeldAmount,
    decimal AvailableBalance,
    DateTimeOffset OpenedAt);
