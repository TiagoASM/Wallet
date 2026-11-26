using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wallet.Ledger.Domain.Accounts;
using Wallet.SharedKernel;

namespace Wallet.Ledger.Infrastructure.Persistence.Configurations;

internal sealed class HoldConfiguration : IEntityTypeConfiguration<Hold>
{
    public void Configure(EntityTypeBuilder<Hold> builder)
    {
        builder.ToTable("HOLDS");

        builder.HasKey(hold => hold.Id);

        builder.Property(hold => hold.Id)
            .HasColumnName("ID")
            .ValueGeneratedNever();

        builder.Property<AccountId>("AccountId")
            .HasColumnName("ACCOUNT_ID");

        builder.Property(hold => hold.Reference)
            .HasColumnName("REFERENCE");

        builder.ComplexProperty(hold => hold.Amount, amount =>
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

        builder.Property(hold => hold.Status)
            .HasColumnName("STATUS")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsUnicode(false);

        builder.Property(hold => hold.CreatedAt)
            .HasColumnName("CREATED_AT");

        builder.Property(hold => hold.ClosedAt)
            .HasColumnName("CLOSED_AT");

        // Same rule as Account.PlaceHold, enforced by the database too: one hold per operation per account.
        builder.HasIndex("AccountId", nameof(Hold.Reference))
            .IsUnique()
            .HasDatabaseName("UX_HOLDS_ACCOUNT_REFERENCE");

        builder.Ignore(hold => hold.IsActive);
    }
}
