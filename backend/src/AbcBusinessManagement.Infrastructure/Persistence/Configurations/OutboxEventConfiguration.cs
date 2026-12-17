using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AbcBusinessManagement.Infrastructure.Persistence.Configurations;

public class OutboxEventConfiguration : IEntityTypeConfiguration<OutboxEvent>
{
    public void Configure(EntityTypeBuilder<OutboxEvent> builder)
    {
        builder.ToTable("outbox_events", table =>
        {
            table.HasCheckConstraint(
                "ck_outbox_events_status",
                "status IN ('Pending', 'Processing', 'Processed', 'Failed')");
            table.HasCheckConstraint(
                "ck_outbox_events_retry_count",
                "retry_count >= 0");
            table.HasCheckConstraint(
                "ck_outbox_events_max_retries",
                "max_retries >= 1");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.EventType).HasColumnName("event_type").HasMaxLength(100).IsRequired();
        builder.Property(x => x.AggregateType).HasColumnName("aggregate_type").HasMaxLength(50).IsRequired();
        builder.Property(x => x.AggregateId).HasColumnName("aggregate_id").IsRequired();
        builder.Property(x => x.PayloadJson).HasColumnName("payload_json").HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(150).IsRequired();
        builder.Property(x => x.Status).HasColumnName("status").HasMaxLength(20)
            .HasDefaultValue(OutboxEventStatuses.Pending).IsRequired();
        builder.Property(x => x.RetryCount).HasColumnName("retry_count").HasDefaultValue(0).IsRequired();
        builder.Property(x => x.MaxRetries).HasColumnName("max_retries").HasDefaultValue(5).IsRequired();
        builder.Property(x => x.NextAttemptAt).HasColumnName("next_attempt_at").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.LockedUntil).HasColumnName("locked_until").HasColumnType("timestamp with time zone");
        builder.Property(x => x.LastError).HasColumnName("last_error").HasColumnType("text");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.ProcessedAt).HasColumnName("processed_at").HasColumnType("timestamp with time zone");

        builder.HasIndex(x => x.IdempotencyKey)
            .IsUnique()
            .HasDatabaseName("ux_outbox_events_idempotency_key");

        builder.HasIndex(x => new { x.Status, x.NextAttemptAt })
            .HasFilter("status IN ('Pending', 'Processing')")
            .HasDatabaseName("ix_outbox_events_status_next_attempt");

        builder.HasIndex(x => x.CreatedAt)
            .IsDescending()
            .HasDatabaseName("ix_outbox_events_created_at");
    }
}
