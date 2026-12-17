using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AbcBusinessManagement.Infrastructure.Persistence.Configurations;

public class WorkflowStepInstanceConfiguration : IEntityTypeConfiguration<WorkflowStepInstance>
{
    public void Configure(EntityTypeBuilder<WorkflowStepInstance> builder)
    {
        builder.ToTable("workflow_step_instances", table =>
        {
            table.HasCheckConstraint(
                "ck_workflow_step_instances_order",
                "step_order >= 1");
            table.HasCheckConstraint(
                "ck_workflow_step_instances_status",
                "status IN ('Pending', 'InProgress', 'Approved', 'Rejected', 'RevisionRequested', 'Skipped')");
            table.HasCheckConstraint(
                "ck_workflow_step_instances_role",
                "required_role IN ('Sales', 'Operations', 'Accounting', 'Legal', 'Management', 'Admin')");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.WorkflowInstanceId).HasColumnName("workflow_instance_id").IsRequired();
        builder.Property(x => x.StepOrder).HasColumnName("step_order").IsRequired();
        builder.Property(x => x.StepName).HasColumnName("step_name").HasMaxLength(150).IsRequired();
        builder.Property(x => x.RequiredRole).HasColumnName("required_role").HasMaxLength(30).IsRequired();
        builder.Property(x => x.AssigneeUserId).HasColumnName("assignee_user_id").IsRequired();
        builder.Property(x => x.AssigneeName).HasColumnName("assignee_name").HasMaxLength(200).IsRequired();
        builder.Property(x => x.Status).HasColumnName("status").HasMaxLength(30).HasDefaultValue(WorkflowStepStatuses.Pending).IsRequired();
        builder.Property(x => x.Decision).HasColumnName("decision").HasMaxLength(30);
        builder.Property(x => x.Comment).HasColumnName("comment").HasColumnType("text");
        builder.Property(x => x.ActedByUserId).HasColumnName("acted_by_user_id");
        builder.Property(x => x.ActedByName).HasColumnName("acted_by_name").HasMaxLength(200);
        builder.Property(x => x.ActedAt).HasColumnName("acted_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.Version).HasColumnName("version").HasDefaultValue(1).IsRequired().IsConcurrencyToken();

        builder.HasOne(x => x.WorkflowInstance)
            .WithMany(w => w.Steps)
            .HasForeignKey(x => x.WorkflowInstanceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.AssigneeUser)
            .WithMany()
            .HasForeignKey(x => x.AssigneeUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ActedByUser)
            .WithMany()
            .HasForeignKey(x => x.ActedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.WorkflowInstanceId, x.StepOrder })
            .IsUnique()
            .HasDatabaseName("ux_workflow_step_instances_order");

        builder.HasIndex(x => new { x.AssigneeUserId, x.Status })
            .HasDatabaseName("ix_workflow_step_instances_assignee_status");
    }
}
