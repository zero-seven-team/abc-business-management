using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AbcBusinessManagement.Infrastructure.Persistence.Configurations;

public class ActualVolumeRecordConfiguration : IEntityTypeConfiguration<ActualVolumeRecord>
{
    public void Configure(EntityTypeBuilder<ActualVolumeRecord> builder)
    {
        builder.ToTable("actual_volume_records", table =>
        {
            table.HasCheckConstraint(
                "ck_actual_volume_records_code",
                "volume_code ~ '^SL-[0-9]{4}-[0-9]{3,}$'");
            table.HasCheckConstraint(
                "ck_actual_volume_records_billing_period",
                "billing_period ~ '^[0-9]{4}-(0[1-9]|1[0-2])$'");
            table.HasCheckConstraint(
                "ck_actual_volume_records_dates",
                "period_from <= period_to");
            table.HasCheckConstraint(
                "ck_actual_volume_records_status",
                "status IN ('Draft', 'Reconciled', 'Locked')");
            table.HasCheckConstraint(
                "ck_actual_volume_records_unlock_count",
                "unlock_count >= 0");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.VolumeCode).HasColumnName("volume_code").HasMaxLength(30).IsRequired();
        builder.Property(x => x.CustomerId).HasColumnName("customer_id").IsRequired();
        builder.Property(x => x.ContractId).HasColumnName("contract_id").IsRequired();
        builder.Property(x => x.BillingPeriod).HasColumnName("billing_period").HasMaxLength(7).IsRequired();
        builder.Property(x => x.PeriodFrom).HasColumnName("period_from").HasColumnType("date").IsRequired();
        builder.Property(x => x.PeriodTo).HasColumnName("period_to").HasColumnType("date").IsRequired();
        builder.Property(x => x.Status).HasColumnName("status").HasMaxLength(20)
            .HasDefaultValue(ActualVolumeStatusConstants.Draft).IsRequired();
        builder.Property(x => x.IsBilled).HasColumnName("is_billed").HasDefaultValue(false).IsRequired();
        builder.Property(x => x.Notes).HasColumnName("notes").HasMaxLength(1000);
        builder.Property(x => x.ReconciledBy).HasColumnName("reconciled_by").HasMaxLength(200);
        builder.Property(x => x.ReconciledAt).HasColumnName("reconciled_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.LockedBy).HasColumnName("locked_by").HasMaxLength(200);
        builder.Property(x => x.LockedAt).HasColumnName("locked_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.UnlockedBy).HasColumnName("unlocked_by").HasMaxLength(200);
        builder.Property(x => x.UnlockedAt).HasColumnName("unlocked_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.UnlockReason).HasColumnName("unlock_reason").HasMaxLength(1000);
        builder.Property(x => x.UnlockCount).HasColumnName("unlock_count").HasDefaultValue(0).IsRequired();
        builder.Property(x => x.CreatedBy).HasColumnName("created_by").HasMaxLength(200).IsRequired();
        builder.Property(x => x.UpdatedBy).HasColumnName("updated_by").HasMaxLength(200);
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

        builder.HasIndex(x => x.VolumeCode)
            .IsUnique()
            .HasDatabaseName("ux_actual_volume_records_code");

        builder.HasIndex(x => new { x.ContractId, x.BillingPeriod })
            .IsUnique()
            .HasDatabaseName("ux_actual_volume_records_contract_period");

        builder.HasIndex(x => new { x.CustomerId, x.Status })
            .HasDatabaseName("ix_actual_volume_records_customer_status");

        builder.HasIndex(x => new { x.BillingPeriod, x.Status })
            .HasDatabaseName("ix_actual_volume_records_period_status");
    }
}
