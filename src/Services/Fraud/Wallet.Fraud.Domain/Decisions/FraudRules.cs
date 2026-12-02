namespace Wallet.Fraud.Domain.Decisions;

/// <summary>Names of the rules, used as the reasons of a decision (CLAUDE.md section 2.3).</summary>
public static class FraudRules
{
    public const string HighAmount = "HighAmount";
    public const string Velocity = "Velocity";
    public const string DailyLimit = "DailyLimit";
    public const string NewBeneficiary = "NewBeneficiary";

    /// <summary>
    /// Not a risk rule: the reason the rules were skipped. Money moving between two accounts of the same user stays
    /// with that user, so it is approved with score 0 and kept out of the counters.
    /// </summary>
    public const string OwnAccounts = "OwnAccounts";
}
