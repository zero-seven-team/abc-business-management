using AbcBusinessManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AbcBusinessManagement.Infrastructure.Persistence.Configurations;

public class DocumentTypeConfiguration : IEntityTypeConfiguration<DocumentType>
{
    public void Configure(EntityTypeBuilder<DocumentType> builder)
    {
        builder.ToTable("document_types", table =>
        {
            table.HasCheckConstraint(
                "ck_document_types_code",
                "char_length(btrim(code)) BETWEEN 2 AND 50");
            table.HasCheckConstraint(
                "ck_document_types_code_prefix",
                "char_length(btrim(code_prefix)) BETWEEN 1 AND 20");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.Code).HasColumnName("code").HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
        builder.Property(x => x.CodePrefix).HasColumnName("code_prefix").HasMaxLength(20).IsRequired();
        builder.Property(x => x.RequiresApproval).HasColumnName("requires_approval").HasDefaultValue(true).IsRequired();
        builder.Property(x => x.RequiresESign).HasColumnName("requires_esign").HasDefaultValue(false).IsRequired();
        builder.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true).IsRequired();
        builder.Property(x => x.Description).HasColumnName("description").HasMaxLength(500);
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp with time zone");

        builder.HasIndex(x => x.Code).IsUnique().HasDatabaseName("ux_document_types_code");

        builder.HasData(WorkflowSeedData.DocumentTypes);
    }
}
