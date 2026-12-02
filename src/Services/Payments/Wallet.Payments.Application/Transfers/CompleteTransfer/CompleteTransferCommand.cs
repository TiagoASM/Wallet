namespace Wallet.Payments.Application.Transfers.CompleteTransfer;

/// <summary>How Ledger finished the transfer.</summary>
public enum TransferCompletion
{
    /// <summary>From <c>ledger.settled</c>: the money moved.</summary>
    Settled,

    /// <summary>From <c>ledger.released</c>: the hold was given back.</summary>
    Released,
}

/// <summary>Ledger finished the transfer. Comes from Kafka, never from HTTP.</summary>
public sealed record CompleteTransferCommand(Guid TransferId, TransferCompletion Completion);
