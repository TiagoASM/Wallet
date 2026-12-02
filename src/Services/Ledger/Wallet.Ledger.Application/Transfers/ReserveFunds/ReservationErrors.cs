using Wallet.SharedKernel;

namespace Wallet.Ledger.Application.Transfers.ReserveFunds;

public static class ReservationErrors
{
    public static readonly Error SourceAccountNotFound =
        Error.NotFound("Reservation.SourceAccountNotFound", "The source account does not exist or is not yours.");

    public static readonly Error DestinationAccountNotFound =
        Error.NotFound("Reservation.DestinationAccountNotFound", "The destination account does not exist.");

    public static readonly Error CurrencyMismatch =
        Error.Validation("Reservation.CurrencyMismatch", "Both accounts and the amount must use the same currency.");
}
