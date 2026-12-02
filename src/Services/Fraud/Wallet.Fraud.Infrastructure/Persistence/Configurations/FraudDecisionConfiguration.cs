using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wallet.Fraud.Domain.Decisions;
using Wallet.SharedKernel;

namespace Wallet.Fraud.Infrastructure.Persistence.Configurations;

internal sealed class FraudDecisionConfiguration : IEntityTypeConfiguration<FraudDecision>
{
    public void Configure(EntityTypeBuilder<FraudDecision> builder)
    {
        builder.ToTable("FRAUD_DECISIONS");

        // The transfer id is the key: a second decision for the same transfer cannot be stored.
        builder.HasKey(decision => decision.Id);

        builder.Property(decision => decision.Id)
            .HasColumnName("TRANSFER_ID")
            .ValueGeneratedNever();

        builder.Property(decision => decision.RequestedBy)
            .HasColumnName("REQUESTED_BY")
            .HasMaxLength(100)
            .IsUnicode(false);

        builder.Property(decision => decision.SourceAccountId)
            .HasColumnName("SOURCE_ACCOUNT_ID");

        builder.Property(decision => decision.DestinationAccountId)
            .HasColumnName("DESTINATION_ACCOUNT_ID");

        builder.ComplexProperty(decision => decision.Amount, amount =>
        {
            amount.Property(money => money.Amount)
                .HasColumnName("AMOUNT")
                .HasColumnType("NUMBER(19,4)");

            amount.Property(money => money.Currency)
                .HasColumnName("CURRENCY")
                .HasConversion(currency => currency.Code, code => Currency.Create(code).Value)
                .HasMaxLength(3)
                .IsUnicode(false);
        });

        builder.Property(decision => decision.Score)
            .HasColumnName("SCORE");

        builder.Property(decision => decision.Outcome)
            .HasColumnName("OUTCOME")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsUnicode(false);

        // The rule names as a JSON array (["HighAmount","NewBeneficiary"]). JSON rather than a comma list because an
        // approved transfer often has no reasons, and Oracle stores an empty string as NULL; "[]" is never empty.
        builder.Property<string[]>("_reasons")
            .HasColumnName("REASONS")
            .HasConversion(
                reasons => JsonSerializer.Serialize(reasons, (JsonSerializerOptions?)null),
                column => JsonSerializer.Deserialize<string[]>(column, (JsonSerializerOptions?)null) ?? Array.Empty<string>(),
                new ValueComparer<string[]>(
                    (left, right) => left!.SequenceEqual(right!),
                    reasons => reasons.Aggregate(0, (hash, reason) => HashCode.Combine(hash, reason.GetHashCode())),
                    reasons => reasons.ToArray()))
            .HasMaxLength(200)
            .IsUnicode(false);

        builder.Property(decision => decision.DecidedAt)
            .HasColumnName("DECIDED_AT");

        // The review queue and the audit list decisions by outcome, newest first.
        builder.HasIndex(decision => new { decision.Outcome, decision.DecidedAt })
            .HasDatabaseName("IX_FRAUD_DECISIONS_OUTCOME");

        builder.Ignore(decision => decision.TransferId);
        builder.Ignore(decision => decision.Reasons);
        builder.Ignore(decision => decision.DomainEvents);
    }
}
