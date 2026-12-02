namespace Wallet.Contracts;

/// <summary>Kafka topic names. Each topic has a dead-letter topic named <c>&lt;topic&gt;.dlq</c>.</summary>
public static class Topics
{
    public const string TransfersRequested = "transfers.requested";
    public const string AccountOpened = "ledger.account-opened";
    public const string FundsDeposited = "ledger.funds-deposited";
    public const string FundsReserved = "ledger.funds-reserved";
    public const string ReservationFailed = "ledger.reservation-failed";
    public const string FraudDecided = "fraud.decided";
    public const string SettleRequested = "ledger.settle-requested";
    public const string ReleaseRequested = "ledger.release-requested";
    public const string Settled = "ledger.settled";
    public const string Released = "ledger.released";
    public const string TransfersCompleted = "transfers.completed";
    public const string TransfersFailed = "transfers.failed";
    public const string CardAuthorizationRequested = "cards.authorization-requested";

    public static string DeadLetter(string topic) => $"{topic}.dlq";
}
