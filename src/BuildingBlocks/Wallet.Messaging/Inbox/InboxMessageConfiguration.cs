using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Wallet.Messaging.Inbox;

/// <summary>
/// Maps <see cref="InboxMessage"/> to <c>INBOX_MESSAGES</c> in the schema of the DbContext that applies it:
/// <c>modelBuilder.ApplyConfiguration(new InboxMessageConfiguration())</c>.
/// </summary>
public sealed class InboxMessageConfiguration : IEntityTypeConfiguration<InboxMessage>
{
    public void Configure(EntityTypeBuilder<InboxMessage> builder)
    {
        builder.ToTable("INBOX_MESSAGES");

        // The key itself makes a second "processed" row for the same event and handler impossible.
        builder.HasKey(message => new { message.EventId, message.Consumer });

        builder.Property(message => message.EventId).HasColumnName("EVENT_ID").ValueGeneratedNever();
        builder.Property(message => message.Consumer).HasColumnName("CONSUMER").HasMaxLength(200).IsUnicode(false);
        builder.Property(message => message.EventType).HasColumnName("EVENT_TYPE").HasMaxLength(200).IsUnicode(false);
        builder.Property(message => message.ProcessedAt).HasColumnName("PROCESSED_AT");
    }
}
