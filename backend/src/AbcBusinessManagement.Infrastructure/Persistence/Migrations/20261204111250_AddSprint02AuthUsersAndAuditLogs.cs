using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AbcBusinessManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSprint02AuthUsersAndAuditLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "legal_representative",
                table: "customers",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "updated_by",
                table: "contracts",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "audit_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    entity_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    entity_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    action = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    actor_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    actor_role = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    previous_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    new_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    old_values_json = table.Column<string>(type: "jsonb", nullable: true),
                    new_values_json = table.Column<string>(type: "jsonb", nullable: true),
                    note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    trace_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    occurred_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_audit_logs", x => x.id);
                    table.CheckConstraint("ck_audit_logs_action", "char_length(btrim(action)) >= 2");
                    table.CheckConstraint("ck_audit_logs_entity_type", "char_length(btrim(entity_type)) >= 2");
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    employee_code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    username = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    full_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    email = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    password_hash = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    role = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    department = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Active"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.id);
                    table.CheckConstraint("ck_users_full_name", "char_length(btrim(full_name)) BETWEEN 2 AND 150");
                    table.CheckConstraint("ck_users_role", "role IN ('Sales', 'Operations', 'Accounting', 'Legal', 'Management', 'Admin')");
                    table.CheckConstraint("ck_users_status", "status IN ('Active', 'Locked')");
                    table.CheckConstraint("ck_users_username", "char_length(btrim(username)) BETWEEN 3 AND 50");
                });

            migrationBuilder.UpdateData(
                table: "customers",
                keyColumn: "id",
                keyValue: new Guid("11111111-1111-1111-1111-111111111101"),
                column: "legal_representative",
                value: "Nguyễn Quốc Hưng");

            migrationBuilder.UpdateData(
                table: "customers",
                keyColumn: "id",
                keyValue: new Guid("11111111-1111-1111-1111-111111111102"),
                column: "legal_representative",
                value: "Phạm Văn Hải");

            migrationBuilder.UpdateData(
                table: "customers",
                keyColumn: "id",
                keyValue: new Guid("11111111-1111-1111-1111-111111111104"),
                column: "legal_representative",
                value: "Lê Minh Phát");

            migrationBuilder.InsertData(
                table: "users",
                columns: new[] { "id", "created_at", "department", "email", "employee_code", "full_name", "password_hash", "role", "status", "updated_at", "username" },
                values: new object[,]
                {
                    { new Guid("22222222-2222-2222-2222-222222222201"), new DateTime(2026, 11, 6, 0, 0, 0, 0, DateTimeKind.Utc), "Quản trị hệ thống", "admin@abclogistics.vn", "QT-001", "Quản trị hệ thống", "AQAAAAIAAYagAAAAEPdFayMPkpUxFsu/JJzc78spIEs5ui9ulzDcpXfvw5Sq7UJhYAuU7/bQvSGGsiQVDA==", "Admin", "Active", null, "admin" },
                    { new Guid("22222222-2222-2222-2222-222222222202"), new DateTime(2026, 11, 6, 0, 0, 0, 0, DateTimeKind.Utc), "Phòng Kinh doanh", "an.nguyen@abclogistics.vn", "NV-KD-001", "Nguyễn Văn An", "AQAAAAIAAYagAAAAEEUbFaFWGqZ2/aXuMz8AoYxYCabnx2RkDTWRj5+/txojJIloOIjTDfT8coKGAWbgRQ==", "Sales", "Active", null, "an.nguyen" },
                    { new Guid("22222222-2222-2222-2222-222222222203"), new DateTime(2026, 11, 6, 0, 0, 0, 0, DateTimeKind.Utc), "Phòng Khai thác", "binh.tran@abclogistics.vn", "NV-KT-001", "Trần Quốc Bình", "AQAAAAIAAYagAAAAEJDDeW1s6/mBubrFbLtTvaQuQTP5/Mi3p5vlm5sPc1Wx6JYgWX1uFsT+g98DNNiinQ==", "Operations", "Active", null, "binh.tran" },
                    { new Guid("22222222-2222-2222-2222-222222222204"), new DateTime(2026, 11, 6, 0, 0, 0, 0, DateTimeKind.Utc), "Phòng Kế toán", "chi.le@abclogistics.vn", "NV-KE-001", "Lê Thị Mai Chi", "AQAAAAIAAYagAAAAEAAaY9K8GuEN+wanmY/SEQJY8ys7M78a30ix4eMNJgqpPqssIFNKJs1wxxTQYKuAxQ==", "Accounting", "Active", null, "chi.le" },
                    { new Guid("22222222-2222-2222-2222-222222222205"), new DateTime(2026, 11, 6, 0, 0, 0, 0, DateTimeKind.Utc), "Phòng Pháp chế", "dung.pham@abclogistics.vn", "NV-PC-001", "Phạm Minh Dũng", "AQAAAAIAAYagAAAAEIbBGWgsYGq8o0OCaOP6BPz0Ih92uIBLrb5lcB/qdL/t945o4ZGqeuD1oOnORXVGBg==", "Legal", "Active", null, "dung.pham" },
                    { new Guid("22222222-2222-2222-2222-222222222206"), new DateTime(2026, 11, 6, 0, 0, 0, 0, DateTimeKind.Utc), "Ban Giám đốc", "huy.vo@abclogistics.vn", "BGD-001", "Võ Hoàng Huy", "AQAAAAIAAYagAAAAEFrrig5DlfhUcBNN0HK6Yc7Uzhd1+4uLVYsaSodXzH4IrjitoHh000Mr8s72z73F7A==", "Management", "Active", null, "huy.vo" }
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_contracts_status",
                table: "contracts",
                sql: "status IN ('Draft', 'Submitted', 'UnderReview', 'RevisionRequested', 'Approved', 'Active', 'Rejected', 'Expired', 'Cancelled')");

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_actor_id",
                table: "audit_logs",
                column: "actor_id");

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_entity_occurred_at",
                table: "audit_logs",
                columns: new[] { "entity_type", "entity_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_occurred_at",
                table: "audit_logs",
                column: "occurred_at");

            migrationBuilder.CreateIndex(
                name: "ux_users_email",
                table: "users",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_users_employee_code",
                table: "users",
                column: "employee_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_users_username",
                table: "users",
                column: "username",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "audit_logs");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropCheckConstraint(
                name: "ck_contracts_status",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "legal_representative",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "updated_by",
                table: "contracts");
        }
    }
}
