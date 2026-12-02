using Wallet.SharedKernel;

namespace Wallet.Fraud.Domain.Decisions;

public static class FraudErrors
{
    public static readonly Error TransferRequired =
        Error.Validation("Fraud.TransferRequired", "A decision must belong to a transfer.");

    public static readonly Error RequesterRequired =
        Error.Validation("Fraud.RequesterRequired", "A decision must know who requested the transfer.");
}
