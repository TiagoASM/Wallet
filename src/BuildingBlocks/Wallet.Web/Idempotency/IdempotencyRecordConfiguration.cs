using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Wallet.Web.Idempotency;

/// <summary>
/// Maps <see cref="IdempotencyRecord"/> to <c>IDEMPOTENCY_KEYS</c> in the schema of the DbContext that applies it:
/// <c>modelBuilder.ApplyConfiguration(new IdempotencyRecordConfiguration())</c>.
/// </summary>
public sealed class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
    {
        builder.ToTable("IDEMPOTENCY_KEYS");

        // The primary key is what makes two simultaneous requests with the same key impossible:
        // the database accepts only one insert.
        builder.HasKey(record => new { record.UserId, record.Key });

        builder.Property(record => record.UserId).HasColumnName("USER_ID").HasMaxLength(100).IsUnicode(false);
        builder.Property(record => record.Key).HasColumnName("IDEMPOTENCY_KEY").HasMaxLength(IdempotencyMiddleware.MaxKeyLength).IsUnicode(false);
        builder.Property(record => record.RequestHash).HasColumnName("REQUEST_HASH").HasMaxLength(64).IsUnicode(false);
        builder.Property(record => record.CreatedAt).HasColumnName("CREATED_AT");
        builder.Property(record => record.CompletedAt).HasColumnName("COMPLETED_AT");
        builder.Property(record => record.StatusCode).HasColumnName("STATUS_CODE");
        builder.Property(record => record.ContentType).HasColumnName("CONTENT_TYPE").HasMaxLength(100).IsUnicode(false);
        builder.Property(record => record.ResponseBody).HasColumnName("RESPONSE_BODY").HasColumnType("CLOB");
    }
}
