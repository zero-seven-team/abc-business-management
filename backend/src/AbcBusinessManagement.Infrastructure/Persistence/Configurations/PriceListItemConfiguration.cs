using AbcBusinessManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AbcBusinessManagement.Infrastructure.Persistence.Configurations;

public class PriceListItemConfiguration : IEntityTypeConfiguration<PriceListItem>
{
    public void Configure(EntityTypeBuilder<PriceListItem> builder)
    {
        builder.ToTable("price_list_items", table =>
        {
            table.HasCheckConstraint(
                "ck_price_list_items_service_code",
                "char_length(btrim(service_code)) BETWEEN 2 AND 50");
            table.HasCheckConstraint(
                "ck_price_list_items_service_name",
                "char_length(btrim(service_name)) BETWEEN 2 AND 250");
            table.HasCheckConstraint(
                "ck_price_list_items_unit",
                "unit_of_measure IN ('CONTAINER', 'TON', 'TRIP', 'STORAGE_DAY', 'EQUIPMENT_HOUR')");
            table.HasCheckConstraint(
                "ck_price_list_items_unit_price",
                "unit_price > 0");
            table.HasCheckConstraint(
                "ck_price_list_items_vat_rate",
                "vat_rate >= 0 AND vat_rate <= 100");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.PriceListId).HasColumnName("price_list_id").IsRequired();
        builder.Property(x => x.ServiceCode).HasColumnName("service_code").HasMaxLength(50).IsRequired();
        builder.Property(x => x.ServiceName).HasColumnName("service_name").HasMaxLength(250).IsRequired();
        builder.Property(x => x.UnitOfMeasure).HasColumnName("unit_of_measure").HasMaxLength(30).IsRequired();
        builder.Property(x => x.UnitPrice).HasColumnName("unit_price").HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.VatRate).HasColumnName("vat_rate").HasPrecision(5, 2).HasDefaultValue(8m).IsRequired();
        builder.Property(x => x.Description).HasColumnName("description").HasMaxLength(500);
        builder.Property(x => x.SortOrder).HasColumnName("sort_order").HasDefaultValue(1).IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp with time zone");

        builder.HasOne(x => x.PriceList)
            .WithMany(p => p.Items)
            .HasForeignKey(x => x.PriceListId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.PriceListId, x.ServiceCode })
            .IsUnique()
            .HasDatabaseName("ux_price_list_items_price_list_service_code");
    }
}
