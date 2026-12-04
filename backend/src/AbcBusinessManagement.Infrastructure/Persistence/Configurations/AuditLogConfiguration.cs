using AbcBusinessManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AbcBusinessManagement.Infrastructure.Persistence.Configurations;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("audit_logs", table =>
        {
            table.HasCheckConstraint(
                "ck_audit_logs_entity_type",
                "char_length(btrim(entity_type)) >= 2");
            table.HasCheckConstraint(
                "ck_audit_logs_action",
                "char_length(btrim(action)) >= 2");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.EntityType).HasColumnName("entity_type").HasMaxLength(50).IsRequired();
        builder.Property(x => x.EntityId).HasColumnName("entity_id").IsRequired();
        builder.Property(x => x.EntityCode).HasColumnName("entity_code").HasMaxLength(100).IsRequired();
        builder.Property(x => x.Action).HasColumnName("action").HasMaxLength(50).IsRequired();
        builder.Property(x => x.ActorId).HasColumnName("actor_id");
        builder.Property(x => x.ActorName).HasColumnName("actor_name").HasMaxLength(150).IsRequired();
        builder.Property(x => x.ActorRole).HasColumnName("actor_role").HasMaxLength(50).IsRequired();
        builder.Property(x => x.PreviousStatus).HasColumnName("previous_status").HasMaxLength(50);
        builder.Property(x => x.NewStatus).HasColumnName("new_status").HasMaxLength(50);
        builder.Property(x => x.OldValuesJson).HasColumnName("old_values_json").HasColumnType("jsonb");
        builder.Property(x => x.NewValuesJson).HasColumnName("new_values_json").HasColumnType("jsonb");
        builder.Property(x => x.Note).HasColumnName("note").HasMaxLength(1000);
        builder.Property(x => x.TraceId).HasColumnName("trace_id").HasMaxLength(100);
        builder.Property(x => x.OccurredAt).HasColumnName("occurred_at").HasColumnType("timestamp with time zone").IsRequired();

        builder.HasIndex(x => new { x.EntityType, x.EntityId, x.OccurredAt })
            .HasDatabaseName("ix_audit_logs_entity_occurred_at");
        builder.HasIndex(x => x.OccurredAt)
            .HasDatabaseName("ix_audit_logs_occurred_at");
        builder.HasIndex(x => x.ActorId)
            .HasDatabaseName("ix_audit_logs_actor_id");
    }
}
