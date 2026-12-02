namespace Wallet.Payments.Domain.Transfers;

/// <summary>The saga states of CLAUDE.md section 2.2. Only <see cref="Pending"/> is reached so far; the rest arrive with the consumers.</summary>
public enum TransferStatus
{
    Pending,
    FundsReserved,
    FraudApproved,
    FraudReview,
    Settled,
    Released,
    Failed,
}
