using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wallet.Ledger.Domain.Accounts;
using Wallet.SharedKernel;

namespace Wallet.Ledger.Infrastructure.Persistence.Configurations;

internal sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        // Second safety net behind the domain rule: only the clearing account may have a negative balance.
        builder.ToTable("ACCOUNTS", table => table.HasCheckConstraint(
            "CK_ACCOUNTS_NON_NEGATIVE_BALANCE",
            $"TYPE = '{nameof(AccountType.Clearing)}' OR BALANCE >= 0"));

        builder.HasKey(account => account.Id);

        builder.Property(account => account.Id)
            .HasColumnName("ID")
            .HasConversion(id => id.Value, value => new AccountId(value));

        builder.Property(account => account.Type)
            .HasColumnName("TYPE")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsUnicode(false);

        builder.Property(account => account.OwnerId)
            .HasColumnName("OWNER_ID")
            .HasMaxLength(100)
            .IsUnicode(false);

        builder.Property(account => account.Currency)
            .HasColumnName("CURRENCY")
            .HasConversion(currency => currency.Code, code => Currency.Create(code).Value)
            .HasMaxLength(3)
            .IsUnicode(false);

        builder.Property(account => account.OpenedAt)
            .HasColumnName("OPENED_AT");

        builder.ComplexProperty(account => account.Balance, balance =>
        {
            balance.Property(money => money.Amount)
                .HasColumnName("BALANCE")
                .HasColumnType("NUMBER(19,4)");

            balance.Property(money => money.Currency)
                .HasColumnName("BALANCE_CURRENCY")
                .HasConversion(currency => currency.Code, code => Currency.Create(code).Value)
                .HasMaxLength(3)
                .IsUnicode(false);
        });

        // Optimistic concurrency: LedgerDbContext increments VERSION whenever the account or one of its holds
        // changes, and the UPDATE only succeeds if nobody else changed the account in the meantime.
        builder.Property<long>(LedgerDbContext.AccountVersionProperty)
            .HasColumnName("VERSION")
            .IsConcurrencyToken();

        builder.HasMany(account => account.Holds)
            .WithOne()
            .HasForeignKey("AccountId")
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(account => account.Holds)
            .HasField("_holds")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(account => account.OwnerId)
            .HasDatabaseName("IX_ACCOUNTS_OWNER_ID");

        builder.Ignore(account => account.HeldAmount);
        builder.Ignore(account => account.AvailableBalance);
        builder.Ignore(account => account.AllowsNegativeBalance);
        builder.Ignore(account => account.DomainEvents);
    }
}
