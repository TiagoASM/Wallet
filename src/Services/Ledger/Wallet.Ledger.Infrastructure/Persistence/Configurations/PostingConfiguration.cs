using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wallet.Ledger.Domain.Accounts;
using Wallet.Ledger.Domain.Transactions;
using Wallet.SharedKernel;

namespace Wallet.Ledger.Infrastructure.Persistence.Configurations;

internal sealed class PostingConfiguration : IEntityTypeConfiguration<Posting>
{
    public void Configure(EntityTypeBuilder<Posting> builder)
    {
        builder.ToTable("POSTINGS");

        builder.HasKey(posting => posting.Id);

        builder.Property(posting => posting.Id)
            .HasColumnName("ID")
            .ValueGeneratedNever();

        builder.Property<LedgerTransactionId>("TransactionId")
            .HasColumnName("TRANSACTION_ID");

        builder.Property(posting => posting.AccountId)
            .HasColumnName("ACCOUNT_ID")
            .HasConversion(id => id.Value, value => new AccountId(value));

        builder.Property(posting => posting.Direction)
            .HasColumnName("DIRECTION")
            .HasConversion<string>()
            .HasMaxLength(10)
            .IsUnicode(false);

        builder.ComplexProperty(posting => posting.Amount, amount =>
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

        // A posting must point at a real account; no navigation, because the domain keeps the aggregates separate.
        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(posting => posting.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        // Statements read all postings of one account.
        builder.HasIndex(posting => posting.AccountId)
            .HasDatabaseName("IX_POSTINGS_ACCOUNT_ID");
    }
}
