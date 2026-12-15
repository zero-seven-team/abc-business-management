using AbcBusinessManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AbcBusinessManagement.Infrastructure.Persistence.Configurations;

public class WorkflowDefinitionConfiguration : IEntityTypeConfiguration<WorkflowDefinition>
{
    public void Configure(EntityTypeBuilder<WorkflowDefinition> builder)
    {
        builder.ToTable("workflow_definitions", table =>
        {
            table.HasCheckConstraint("ck_workflow_definitions_version", "version >= 1");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.DocumentTypeId).HasColumnName("document_type_id").IsRequired();
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
        builder.Property(x => x.Version).HasColumnName("version").HasDefaultValue(1).IsRequired();
        builder.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(false).IsRequired();
        builder.Property(x => x.Description).HasColumnName("description").HasMaxLength(500);
        builder.Property(x => x.CreatedBy).HasColumnName("created_by").HasMaxLength(100).IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp with time zone");

        builder.HasOne(x => x.DocumentType)
            .WithMany(d => d.WorkflowDefinitions)
            .HasForeignKey(x => x.DocumentTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.DocumentTypeId, x.Version })
            .IsUnique()
            .HasDatabaseName("ux_workflow_definitions_doc_type_version");

        builder.HasIndex(x => x.DocumentTypeId)
            .IsUnique()
            .HasFilter("is_active = true")
            .HasDatabaseName("ux_workflow_definitions_active_doc_type");

        builder.HasData(WorkflowSeedData.WorkflowDefinitions);
    }
}
