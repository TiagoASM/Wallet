namespace Wallet.Fraud.Domain.Decisions;

/// <summary>
/// Points and thresholds of the rules. The defaults are those of CLAUDE.md section 2.3; the API overrides them from
/// the <c>Fraud</c> section of appsettings.json.
/// </summary>
public sealed record FraudPolicy
{
    public const int MaxScore = 100;

    public static FraudPolicy Default { get; } = new();

    public decimal HighAmountThreshold { get; init; } = 1_000m;

    public int HighAmountPoints { get; init; } = 40;

    /// <summary>This many transfers by the same user inside <see cref="VelocityWindow"/>, this one included.</summary>
    public int VelocityMaxTransfers { get; init; } = 5;

    public TimeSpan VelocityWindow { get; init; } = TimeSpan.FromMinutes(10);

    public int VelocityPoints { get; init; } = 60;

    /// <summary>Most a user may have approved in one (UTC) day, this transfer included.</summary>
    public decimal DailyLimit { get; init; } = 5_000m;

    public int DailyLimitPoints { get; init; } = 80;

    public decimal NewBeneficiaryMinAmount { get; init; } = 500m;

    public int NewBeneficiaryPoints { get; init; } = 30;

    public int ReviewScore { get; init; } = 50;

    public int RejectScore { get; init; } = 80;

    /// <summary>Settings that would make the engine meaningless; empty when the policy is usable.</summary>
    public IEnumerable<string> Problems()
    {
        if (HighAmountThreshold <= 0 || DailyLimit <= 0 || NewBeneficiaryMinAmount < 0)
        {
            yield return "Amounts must be positive.";
        }

        if (VelocityMaxTransfers < 1 || VelocityWindow <= TimeSpan.Zero)
        {
            yield return "Velocity needs at least one transfer and a positive window.";
        }

        if (HighAmountPoints < 0 || VelocityPoints < 0 || DailyLimitPoints < 0 || NewBeneficiaryPoints < 0)
        {
            yield return "Points cannot be negative.";
        }

        if (ReviewScore <= 0 || ReviewScore >= RejectScore || RejectScore > MaxScore)
        {
            yield return $"Scores must satisfy 0 < ReviewScore < RejectScore <= {MaxScore}.";
        }
    }
}
