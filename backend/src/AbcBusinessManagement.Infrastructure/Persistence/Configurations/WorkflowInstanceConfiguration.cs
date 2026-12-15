using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AbcBusinessManagement.Infrastructure.Persistence.Configurations;

public class WorkflowInstanceConfiguration : IEntityTypeConfiguration<WorkflowInstance>
{
    public void Configure(EntityTypeBuilder<WorkflowInstance> builder)
    {
        builder.ToTable("workflow_instances", table =>
        {
            table.HasCheckConstraint(
                "ck_workflow_instances_status",
                "status IN ('InProgress', 'Approved', 'Rejected', 'RevisionRequested', 'Cancelled')");
            table.HasCheckConstraint(
                "ck_workflow_instances_current_step_order",
                "current_step_order >= 1");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.DocumentTypeCode).HasColumnName("document_type_code").HasMaxLength(50).IsRequired();
        builder.Property(x => x.DocumentId).HasColumnName("document_id").IsRequired();
        builder.Property(x => x.DocumentCode).HasColumnName("document_code").HasMaxLength(50).IsRequired();
        builder.Property(x => x.DocumentTitle).HasColumnName("document_title").HasMaxLength(255).IsRequired();
        builder.Property(x => x.WorkflowDefinitionId).HasColumnName("workflow_definition_id").IsRequired();
        builder.Property(x => x.WorkflowDefinitionVersion).HasColumnName("workflow_definition_version").IsRequired();
        builder.Property(x => x.Status).HasColumnName("status").HasMaxLength(30).HasDefaultValue(WorkflowInstanceStatuses.InProgress).IsRequired();
        builder.Property(x => x.CurrentStepOrder).HasColumnName("current_step_order").HasDefaultValue(1).IsRequired();
        builder.Property(x => x.SubmittedByUserId).HasColumnName("submitted_by_user_id").IsRequired();
        builder.Property(x => x.SubmittedByName).HasColumnName("submitted_by_name").HasMaxLength(150).IsRequired();
        builder.Property(x => x.SubmittedAt).HasColumnName("submitted_at").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.CompletedAt).HasColumnName("completed_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(100);
        builder.Property(x => x.Version).HasColumnName("version").HasDefaultValue(1).IsRequired().IsConcurrencyToken();

        builder.HasOne(x => x.WorkflowDefinition)
            .WithMany()
            .HasForeignKey(x => x.WorkflowDefinitionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.SubmittedByUser)
            .WithMany()
            .HasForeignKey(x => x.SubmittedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Chống double-submit: tại một thời điểm mỗi hồ sơ chỉ có tối đa 1 workflow đang chạy
        builder.HasIndex(x => new { x.DocumentTypeCode, x.DocumentId })
            .IsUnique()
            .HasFilter("status = 'InProgress'")
            .HasDatabaseName("ux_workflow_instances_active_document");

        // Chống gửi trùng theo Idempotency-Key cho cùng một hồ sơ
        builder.HasIndex(x => new { x.DocumentTypeCode, x.DocumentId, x.IdempotencyKey })
            .IsUnique()
            .HasFilter("idempotency_key IS NOT NULL")
            .HasDatabaseName("ux_workflow_instances_idempotency");

        builder.HasIndex(x => new { x.DocumentTypeCode, x.DocumentId, x.SubmittedAt })
            .HasDatabaseName("ix_workflow_instances_document");
    }
}
