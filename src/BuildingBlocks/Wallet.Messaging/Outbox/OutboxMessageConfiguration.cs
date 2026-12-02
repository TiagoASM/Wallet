using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Wallet.Messaging.Outbox;

/// <summary>
/// Maps <see cref="OutboxMessage"/> to <c>OUTBOX_MESSAGES</c> in the schema of the DbContext that applies it,
/// so every service gets its own outbox: <c>modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration())</c>.
/// </summary>
public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("OUTBOX_MESSAGES");

        builder.HasKey(message => message.Id);

        builder.Property(message => message.Id).HasColumnName("ID").ValueGeneratedNever();
        builder.Property(message => message.Type).HasColumnName("TYPE").HasMaxLength(200).IsUnicode(false);
        builder.Property(message => message.Topic).HasColumnName("TOPIC").HasMaxLength(200).IsUnicode(false);
        builder.Property(message => message.Key).HasColumnName("MESSAGE_KEY").HasMaxLength(100).IsUnicode(false);
        // CLOB (large text): an event must never be cut off. Every service in this project uses Oracle.
        builder.Property(message => message.Payload).HasColumnName("PAYLOAD").HasColumnType("CLOB");
        builder.Property(message => message.OccurredAt).HasColumnName("OCCURRED_AT");
        builder.Property(message => message.ProcessedAt).HasColumnName("PROCESSED_AT");
        builder.Property(message => message.Attempts).HasColumnName("ATTEMPTS");
        builder.Property(message => message.LastError).HasColumnName("LAST_ERROR").HasMaxLength(2000);

        // The publisher looks for unprocessed rows in the order they happened.
        builder.HasIndex(message => new { message.ProcessedAt, message.OccurredAt })
            .HasDatabaseName("IX_OUTBOX_MESSAGES_PENDING");
    }
}
