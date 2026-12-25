using AbcBusinessManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AbcBusinessManagement.Infrastructure.Persistence.Configurations;

public class ActualVolumeItemConfiguration : IEntityTypeConfiguration<ActualVolumeItem>
{
    public void Configure(EntityTypeBuilder<ActualVolumeItem> builder)
    {
        builder.ToTable("actual_volume_items", table =>
        {
            table.HasCheckConstraint(
                "ck_actual_volume_items_service_code",
                "char_length(btrim(service_code)) BETWEEN 2 AND 50");
            table.HasCheckConstraint(
                "ck_actual_volume_items_service_name",
                "char_length(btrim(service_name)) BETWEEN 2 AND 250");
            table.HasCheckConstraint(
                "ck_actual_volume_items_service_category",
                "service_category IN ('CONTAINER_OPS', 'TRANSPORT', 'WAREHOUSING', 'HANDLING')");
            table.HasCheckConstraint(
                "ck_actual_volume_items_unit",
                "unit_of_measure IN ('CONTAINER', 'TON', 'TRIP', 'STORAGE_DAY', 'EQUIPMENT_HOUR')");
            table.HasCheckConstraint(
                "ck_actual_volume_items_quantity",
                "quantity > 0");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.ActualVolumeRecordId).HasColumnName("actual_volume_record_id").IsRequired();
        builder.Property(x => x.ServiceCode).HasColumnName("service_code").HasMaxLength(50).IsRequired();
        builder.Property(x => x.ServiceName).HasColumnName("service_name").HasMaxLength(250).IsRequired();
        builder.Property(x => x.ServiceCategory).HasColumnName("service_category").HasMaxLength(40).IsRequired();
        builder.Property(x => x.UnitOfMeasure).HasColumnName("unit_of_measure").HasMaxLength(30).IsRequired();
        builder.Property(x => x.Quantity).HasColumnName("quantity").HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.OperationDate).HasColumnName("operation_date").HasColumnType("date");
        builder.Property(x => x.ReferenceNo).HasColumnName("reference_no").HasMaxLength(100);
        builder.Property(x => x.Notes).HasColumnName("notes").HasMaxLength(500);
        builder.Property(x => x.PriceListItemId).HasColumnName("price_list_item_id");
        builder.Property(x => x.SortOrder).HasColumnName("sort_order").HasDefaultValue(1).IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp with time zone");

        builder.HasOne(x => x.ActualVolumeRecord)
            .WithMany(r => r.Items)
            .HasForeignKey(x => x.ActualVolumeRecordId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.PriceListItem)
            .WithMany()
            .HasForeignKey(x => x.PriceListItemId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(x => x.ActualVolumeRecordId)
            .HasDatabaseName("ix_actual_volume_items_record_id");
    }
}
