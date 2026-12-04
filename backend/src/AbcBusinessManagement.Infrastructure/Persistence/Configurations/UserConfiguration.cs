using AbcBusinessManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AbcBusinessManagement.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users", table =>
        {
            table.HasCheckConstraint(
                "ck_users_role",
                "role IN ('Sales', 'Operations', 'Accounting', 'Legal', 'Management', 'Admin')");
            table.HasCheckConstraint(
                "ck_users_status",
                "status IN ('Active', 'Locked')");
            table.HasCheckConstraint(
                "ck_users_username",
                "char_length(btrim(username)) BETWEEN 3 AND 50");
            table.HasCheckConstraint(
                "ck_users_full_name",
                "char_length(btrim(full_name)) BETWEEN 2 AND 150");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.EmployeeCode).HasColumnName("employee_code").HasMaxLength(30).IsRequired();
        builder.Property(x => x.Username).HasColumnName("username").HasMaxLength(50).IsRequired();
        builder.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(150).IsRequired();
        builder.Property(x => x.Email).HasColumnName("email").HasMaxLength(150).IsRequired();
        builder.Property(x => x.PasswordHash).HasColumnName("password_hash").HasMaxLength(500).IsRequired();
        builder.Property(x => x.Role).HasColumnName("role").HasMaxLength(30).IsRequired();
        builder.Property(x => x.Department).HasColumnName("department").HasMaxLength(100).IsRequired();
        builder.Property(x => x.Status).HasColumnName("status").HasMaxLength(20).HasDefaultValue(User.ActiveStatus).IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp with time zone");

        builder.HasIndex(x => x.EmployeeCode).IsUnique().HasDatabaseName("ux_users_employee_code");
        builder.HasIndex(x => x.Username).IsUnique().HasDatabaseName("ux_users_username");
        builder.HasIndex(x => x.Email).IsUnique().HasDatabaseName("ux_users_email");

        builder.HasData(UserSeedData.Users);
    }
}
