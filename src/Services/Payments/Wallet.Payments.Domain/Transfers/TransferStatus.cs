namespace Wallet.Payments.Domain.Transfers;

/// <summary>The saga states of CLAUDE.md section 2.2.</summary>
public enum TransferStatus
{
    /// <summary>Requested; waiting for Ledger to reserve the funds.</summary>
    Pending,

    /// <summary>The hold is placed; waiting for the fraud decision.</summary>
    FundsReserved,

    /// <summary>Hold placed and fraud approved: settlement was requested from Ledger.</summary>
    FraudApproved,

    /// <summary>Hold placed and fraud wants a human look: the hold stays until an analyst decides.</summary>
    FraudReview,

    /// <summary>Hold placed and fraud rejected: the release of the hold was requested from Ledger.</summary>
    FraudRejected,

    /// <summary>The money moved. Final.</summary>
    Settled,

    /// <summary>The hold was released; no money moved. Final.</summary>
    Released,

    /// <summary>Ledger could not reserve the funds; no money was blocked. Final.</summary>
    Failed,
}
