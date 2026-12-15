using AbcBusinessManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AbcBusinessManagement.Infrastructure.Persistence.Configurations;

public class WorkflowStepDefinitionConfiguration : IEntityTypeConfiguration<WorkflowStepDefinition>
{
    public void Configure(EntityTypeBuilder<WorkflowStepDefinition> builder)
    {
        builder.ToTable("workflow_step_definitions", table =>
        {
            table.HasCheckConstraint("ck_workflow_step_definitions_order", "step_order >= 1");
            table.HasCheckConstraint(
                "ck_workflow_step_definitions_role",
                "required_role IN ('Sales', 'Operations', 'Accounting', 'Legal', 'Management', 'Admin')");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.WorkflowDefinitionId).HasColumnName("workflow_definition_id").IsRequired();
        builder.Property(x => x.StepOrder).HasColumnName("step_order").IsRequired();
        builder.Property(x => x.StepName).HasColumnName("step_name").HasMaxLength(150).IsRequired();
        builder.Property(x => x.RequiredRole).HasColumnName("required_role").HasMaxLength(30).IsRequired();
        builder.Property(x => x.DefaultAssigneeUserId).HasColumnName("default_assignee_user_id");
        builder.Property(x => x.AllowReassign).HasColumnName("allow_reassign").HasDefaultValue(true).IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone");

        builder.HasOne(x => x.WorkflowDefinition)
            .WithMany(d => d.Steps)
            .HasForeignKey(x => x.WorkflowDefinitionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.DefaultAssigneeUser)
            .WithMany()
            .HasForeignKey(x => x.DefaultAssigneeUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(x => new { x.WorkflowDefinitionId, x.StepOrder })
            .IsUnique()
            .HasDatabaseName("ux_workflow_step_definitions_order");

        builder.HasData(WorkflowSeedData.WorkflowStepDefinitions);
    }
}
