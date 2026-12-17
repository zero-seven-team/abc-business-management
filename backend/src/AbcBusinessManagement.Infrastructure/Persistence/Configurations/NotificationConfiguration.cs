using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AbcBusinessManagement.Infrastructure.Persistence.Configurations;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications", table =>
        {
            table.HasCheckConstraint(
                "ck_notifications_severity",
                "severity IN ('Info', 'Success', 'Warning', 'Danger')");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.RecipientUserId).HasColumnName("recipient_user_id").IsRequired();
        builder.Property(x => x.OutboxEventId).HasColumnName("outbox_event_id");
        builder.Property(x => x.EventType).HasColumnName("event_type").HasMaxLength(100).IsRequired();
        builder.Property(x => x.Title).HasColumnName("title").HasMaxLength(250).IsRequired();
        builder.Property(x => x.Message).HasColumnName("message").HasColumnType("text").IsRequired();
        builder.Property(x => x.Severity).HasColumnName("severity").HasMaxLength(20)
            .HasDefaultValue(NotificationSeverities.Info).IsRequired();
        builder.Property(x => x.EntityType).HasColumnName("entity_type").HasMaxLength(50);
        builder.Property(x => x.EntityId).HasColumnName("entity_id");
        builder.Property(x => x.EntityCode).HasColumnName("entity_code").HasMaxLength(50);
        builder.Property(x => x.ActionUrl).HasColumnName("action_url").HasMaxLength(300);
        builder.Property(x => x.DedupKey).HasColumnName("dedup_key").HasMaxLength(200).IsRequired();
        builder.Property(x => x.IsRead).HasColumnName("is_read").HasDefaultValue(false).IsRequired();
        builder.Property(x => x.ReadAt).HasColumnName("read_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired();

        builder.HasOne(x => x.RecipientUser)
            .WithMany()
            .HasForeignKey(x => x.RecipientUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.OutboxEvent)
            .WithMany()
            .HasForeignKey(x => x.OutboxEventId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(x => x.DedupKey)
            .IsUnique()
            .HasDatabaseName("ux_notifications_dedup_key");

        builder.HasIndex(x => new { x.RecipientUserId, x.IsRead, x.CreatedAt })
            .IsDescending(false, false, true)
            .HasDatabaseName("ix_notifications_recipient_read_created");
    }
}
