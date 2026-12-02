using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wallet.Payments.Domain.Transfers;
using Wallet.SharedKernel;

namespace Wallet.Payments.Infrastructure.Persistence.Configurations;

internal sealed class TransferConfiguration : IEntityTypeConfiguration<Transfer>
{
    public void Configure(EntityTypeBuilder<Transfer> builder)
    {
        builder.ToTable("TRANSFERS");

        builder.HasKey(transfer => transfer.Id);

        builder.Property(transfer => transfer.Id)
            .HasColumnName("ID")
            .HasConversion(id => id.Value, value => new TransferId(value));

        builder.Property(transfer => transfer.RequestedBy)
            .HasColumnName("REQUESTED_BY")
            .HasMaxLength(100)
            .IsUnicode(false);

        // Plain ids: the accounts live in the Ledger schema, so there is no foreign key to them.
        builder.Property(transfer => transfer.SourceAccountId)
            .HasColumnName("SOURCE_ACCOUNT_ID");

        builder.Property(transfer => transfer.DestinationAccountId)
            .HasColumnName("DESTINATION_ACCOUNT_ID");

        builder.ComplexProperty(transfer => transfer.Amount, amount =>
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

        builder.Property(transfer => transfer.Status)
            .HasColumnName("STATUS")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsUnicode(false);

        builder.Property(transfer => transfer.CreatedAt)
            .HasColumnName("CREATED_AT");

        builder.Property(transfer => transfer.UpdatedAt)
            .HasColumnName("UPDATED_AT");

        builder.Property(transfer => transfer.FailureReason)
            .HasColumnName("FAILURE_REASON")
            .HasMaxLength(100)
            .IsUnicode(false);

        builder.Property(transfer => transfer.FailureDescription)
            .HasColumnName("FAILURE_DESCRIPTION")
            .HasMaxLength(500);

        builder.Property(transfer => transfer.FraudOutcome)
            .HasColumnName("FRAUD_OUTCOME")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsUnicode(false);

        builder.Property(transfer => transfer.FraudScore)
            .HasColumnName("FRAUD_SCORE");

        // Optimistic concurrency: PaymentsDbContext increments VERSION on every change, and the UPDATE only succeeds
        // if nobody changed the transfer in the meantime (e.g. Ledger's answer and Fraud's decision at the same time).
        builder.Property<long>(PaymentsDbContext.TransferVersionProperty)
            .HasColumnName("VERSION")
            .IsConcurrencyToken();

        // The transfer history lists a user's transfers, newest first.
        builder.HasIndex(transfer => new { transfer.RequestedBy, transfer.CreatedAt })
            .HasDatabaseName("IX_TRANSFERS_REQUESTED_BY");

        builder.Ignore(transfer => transfer.DomainEvents);
    }
}
