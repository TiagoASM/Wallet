using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wallet.Ledger.Domain.Transactions;

namespace Wallet.Ledger.Infrastructure.Persistence.Configurations;

internal sealed class LedgerTransactionConfiguration : IEntityTypeConfiguration<LedgerTransaction>
{
    public void Configure(EntityTypeBuilder<LedgerTransaction> builder)
    {
        builder.ToTable("TRANSACTIONS");

        builder.HasKey(transaction => transaction.Id);

        builder.Property(transaction => transaction.Id)
            .HasColumnName("ID")
            .HasConversion(id => id.Value, value => new LedgerTransactionId(value));

        builder.Property(transaction => transaction.Type)
            .HasColumnName("TYPE")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsUnicode(false);

        builder.Property(transaction => transaction.Reference)
            .HasColumnName("REFERENCE");

        builder.Property(transaction => transaction.OccurredAt)
            .HasColumnName("OCCURRED_AT");

        builder.HasMany(transaction => transaction.Postings)
            .WithOne()
            .HasForeignKey("TransactionId")
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(transaction => transaction.Postings)
            .HasField("_postings")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // Lets Payments-related lookups ("what happened to transfer X?") find the transaction quickly.
        builder.HasIndex(transaction => transaction.Reference)
            .HasDatabaseName("IX_TRANSACTIONS_REFERENCE");

        builder.Ignore(transaction => transaction.DomainEvents);
    }
}
