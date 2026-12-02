using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wallet.Fraud.Application.Abstractions;

namespace Wallet.Fraud.Infrastructure.Persistence;

/// <summary>One row of Fraud's copy of account ownership. A read model, not a domain object: it only mirrors Ledger.</summary>
internal sealed class AccountOwnerRecord
{
    public required Guid AccountId { get; init; }

    public required string OwnerId { get; init; }
}

internal sealed class AccountOwnerRecordConfiguration : IEntityTypeConfiguration<AccountOwnerRecord>
{
    public void Configure(EntityTypeBuilder<AccountOwnerRecord> builder)
    {
        builder.ToTable("ACCOUNT_OWNERS");

        builder.HasKey(record => record.AccountId);

        builder.Property(record => record.AccountId)
            .HasColumnName("ACCOUNT_ID")
            .ValueGeneratedNever();

        builder.Property(record => record.OwnerId)
            .HasColumnName("OWNER_ID")
            .HasMaxLength(100)
            .IsUnicode(false);
    }
}

internal sealed class AccountOwners(FraudDbContext context) : IAccountOwners
{
    public Task<string?> GetOwnerAsync(Guid accountId, CancellationToken cancellationToken) =>
        context.Set<AccountOwnerRecord>()
            .Where(record => record.AccountId == accountId)
            .Select(record => record.OwnerId)
            .SingleOrDefaultAsync(cancellationToken);

    public void Add(Guid accountId, string ownerId) =>
        context.Set<AccountOwnerRecord>().Add(new AccountOwnerRecord { AccountId = accountId, OwnerId = ownerId });
}
