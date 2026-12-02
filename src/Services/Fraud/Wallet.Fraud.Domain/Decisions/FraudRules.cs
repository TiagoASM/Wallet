namespace Wallet.Fraud.Domain.Decisions;

/// <summary>Names of the rules, used as the reasons of a decision (CLAUDE.md section 2.3).</summary>
public static class FraudRules
{
    public const string HighAmount = "HighAmount";
    public const string Velocity = "Velocity";
    public const string DailyLimit = "DailyLimit";
    public const string NewBeneficiary = "NewBeneficiary";
}
