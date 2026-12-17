using AbcBusinessManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AbcBusinessManagement.Infrastructure.Persistence.Configurations;

public class DocumentCodeSequenceConfiguration : IEntityTypeConfiguration<DocumentCodeSequence>
{
    public void Configure(EntityTypeBuilder<DocumentCodeSequence> builder)
    {
        builder.ToTable("document_code_sequences", table =>
        {
            table.HasCheckConstraint("ck_document_code_sequences_year", "year >= 2000 AND year <= 2999");
            table.HasCheckConstraint("ck_document_code_sequences_last_number", "last_number >= 0");
        });

        builder.HasKey(x => new { x.DocumentTypeCode, x.Year });
        builder.Property(x => x.DocumentTypeCode).HasColumnName("document_type_code").HasMaxLength(50).IsRequired();
        builder.Property(x => x.Year).HasColumnName("year").IsRequired();
        builder.Property(x => x.LastNumber).HasColumnName("last_number").HasDefaultValue(0).IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp with time zone").IsRequired();
    }
}
