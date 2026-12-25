using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AbcBusinessManagement.Infrastructure.Persistence.Configurations;

public class PriceListConfiguration : IEntityTypeConfiguration<PriceList>
{
    public void Configure(EntityTypeBuilder<PriceList> builder)
    {
        builder.ToTable("price_lists", table =>
        {
            table.HasCheckConstraint(
                "ck_price_lists_code",
                "price_list_code ~ '^BG-[0-9]{4}-[0-9]{3,}$'");
            table.HasCheckConstraint(
                "ck_price_lists_name",
                "char_length(btrim(name)) BETWEEN 3 AND 250");
            table.HasCheckConstraint(
                "ck_price_lists_scope_type",
                "scope_type IN ('Contract', 'Customer')");
            table.HasCheckConstraint(
                "ck_price_lists_scope_contract",
                "(scope_type = 'Contract' AND contract_id IS NOT NULL) OR (scope_type = 'Customer' AND contract_id IS NULL)");
            table.HasCheckConstraint(
                "ck_price_lists_service_category",
                "service_category IN ('CONTAINER_OPS', 'TRANSPORT', 'WAREHOUSING', 'HANDLING')");
            table.HasCheckConstraint(
                "ck_price_lists_version_number",
                "version_number >= 1");
            table.HasCheckConstraint(
                "ck_price_lists_valid_dates",
                "valid_from <= valid_to");
            table.HasCheckConstraint(
                "ck_price_lists_currency",
                "currency = 'VND'");
            table.HasCheckConstraint(
                "ck_price_lists_status",
                "status IN ('Draft', 'Submitted', 'UnderReview', 'RevisionRequested', 'Rejected', 'Approved', 'Effective', 'Superseded', 'Expired')");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.PriceListCode).HasColumnName("price_list_code").HasMaxLength(30).IsRequired();
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(250).IsRequired();
        builder.Property(x => x.ScopeType).HasColumnName("scope_type").HasMaxLength(20)
            .HasDefaultValue(PriceListScopeTypes.Contract).IsRequired();
        builder.Property(x => x.CustomerId).HasColumnName("customer_id").IsRequired();
        builder.Property(x => x.ContractId).HasColumnName("contract_id");
        builder.Property(x => x.ServiceCategory).HasColumnName("service_category").HasMaxLength(40).IsRequired();
        builder.Property(x => x.VersionNumber).HasColumnName("version_number").HasDefaultValue(1).IsRequired();
        builder.Property(x => x.ParentPriceListId).HasColumnName("parent_price_list_id");
        builder.Property(x => x.RootPriceListId).HasColumnName("root_price_list_id").IsRequired();
        builder.Property(x => x.AppliedAddendumId).HasColumnName("applied_addendum_id");
        builder.Property(x => x.ValidFrom).HasColumnName("valid_from").HasColumnType("date").IsRequired();
        builder.Property(x => x.ValidTo).HasColumnName("valid_to").HasColumnType("date").IsRequired();
        builder.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(10).HasDefaultValue("VND").IsRequired();
        builder.Property(x => x.Status).HasColumnName("status").HasMaxLength(30)
            .HasDefaultValue(PriceListStatusConstants.Draft).IsRequired();
        builder.Property(x => x.IsReferencedByBilling).HasColumnName("is_referenced_by_billing").HasDefaultValue(false).IsRequired();
        builder.Property(x => x.Notes).HasColumnName("notes").HasMaxLength(1000);
        builder.Property(x => x.CreatedBy).HasColumnName("created_by").HasMaxLength(200).IsRequired();
        builder.Property(x => x.UpdatedBy).HasColumnName("updated_by").HasMaxLength(200);
        builder.Property(x => x.ApprovedAt).HasColumnName("approved_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.EffectiveAt).HasColumnName("effective_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.SupersededAt).HasColumnName("superseded_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.RowVersion).HasColumnName("row_version").HasDefaultValue(1).IsRequired().IsConcurrencyToken();
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp with time zone");

        builder.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Contract)
            .WithMany()
            .HasForeignKey(x => x.ContractId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ParentPriceList)
            .WithMany()
            .HasForeignKey(x => x.ParentPriceListId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(x => x.PriceListCode)
            .IsUnique()
            .HasDatabaseName("ux_price_lists_code");

        builder.HasIndex(x => new { x.RootPriceListId, x.VersionNumber })
            .IsUnique()
            .HasDatabaseName("ux_price_lists_root_version");

        builder.HasIndex(x => new { x.CustomerId, x.Status })
            .HasDatabaseName("ix_price_lists_customer_status");

        builder.HasIndex(x => new { x.ContractId, x.Status })
            .HasDatabaseName("ix_price_lists_contract_status");

        builder.HasIndex(x => new { x.Status, x.ValidFrom, x.ValidTo })
            .HasDatabaseName("ix_price_lists_lifecycle");
    }
}
