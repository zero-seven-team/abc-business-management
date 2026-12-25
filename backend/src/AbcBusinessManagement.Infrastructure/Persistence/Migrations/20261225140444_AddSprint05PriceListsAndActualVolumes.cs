using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AbcBusinessManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSprint05PriceListsAndActualVolumes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "actual_volume_records",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    volume_code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    contract_id = table.Column<Guid>(type: "uuid", nullable: false),
                    billing_period = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    period_from = table.Column<DateOnly>(type: "date", nullable: false),
                    period_to = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Draft"),
                    is_billed = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    reconciled_by = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    reconciled_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    locked_by = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    locked_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    unlocked_by = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    unlocked_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    unlock_reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    unlock_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    created_by = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    updated_by = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    row_version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_actual_volume_records", x => x.id);
                    table.CheckConstraint("ck_actual_volume_records_billing_period", "billing_period ~ '^[0-9]{4}-(0[1-9]|1[0-2])$'");
                    table.CheckConstraint("ck_actual_volume_records_code", "volume_code ~ '^SL-[0-9]{4}-[0-9]{3,}$'");
                    table.CheckConstraint("ck_actual_volume_records_dates", "period_from <= period_to");
                    table.CheckConstraint("ck_actual_volume_records_status", "status IN ('Draft', 'Reconciled', 'Locked')");
                    table.CheckConstraint("ck_actual_volume_records_unlock_count", "unlock_count >= 0");
                    table.ForeignKey(
                        name: "FK_actual_volume_records_contracts_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_actual_volume_records_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "price_lists",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    price_list_code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    name = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    scope_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Contract"),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    contract_id = table.Column<Guid>(type: "uuid", nullable: true),
                    service_category = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    version_number = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    parent_price_list_id = table.Column<Guid>(type: "uuid", nullable: true),
                    root_price_list_id = table.Column<Guid>(type: "uuid", nullable: false),
                    applied_addendum_id = table.Column<Guid>(type: "uuid", nullable: true),
                    valid_from = table.Column<DateOnly>(type: "date", nullable: false),
                    valid_to = table.Column<DateOnly>(type: "date", nullable: false),
                    currency = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, defaultValue: "VND"),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "Draft"),
                    is_referenced_by_billing = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    created_by = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    updated_by = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    approved_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    effective_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    superseded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    row_version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_price_lists", x => x.id);
                    table.CheckConstraint("ck_price_lists_code", "price_list_code ~ '^BG-[0-9]{4}-[0-9]{3,}$'");
                    table.CheckConstraint("ck_price_lists_currency", "currency = 'VND'");
                    table.CheckConstraint("ck_price_lists_name", "char_length(btrim(name)) BETWEEN 3 AND 250");
                    table.CheckConstraint("ck_price_lists_scope_contract", "(scope_type = 'Contract' AND contract_id IS NOT NULL) OR (scope_type = 'Customer' AND contract_id IS NULL)");
                    table.CheckConstraint("ck_price_lists_scope_type", "scope_type IN ('Contract', 'Customer')");
                    table.CheckConstraint("ck_price_lists_service_category", "service_category IN ('CONTAINER_OPS', 'TRANSPORT', 'WAREHOUSING', 'HANDLING')");
                    table.CheckConstraint("ck_price_lists_status", "status IN ('Draft', 'Submitted', 'UnderReview', 'RevisionRequested', 'Rejected', 'Approved', 'Effective', 'Superseded', 'Expired')");
                    table.CheckConstraint("ck_price_lists_valid_dates", "valid_from <= valid_to");
                    table.CheckConstraint("ck_price_lists_version_number", "version_number >= 1");
                    table.ForeignKey(
                        name: "FK_price_lists_contracts_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_price_lists_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_price_lists_price_lists_parent_price_list_id",
                        column: x => x.parent_price_list_id,
                        principalTable: "price_lists",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "price_list_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    price_list_id = table.Column<Guid>(type: "uuid", nullable: false),
                    service_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    service_name = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    unit_of_measure = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    vat_rate = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false, defaultValue: 8m),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_price_list_items", x => x.id);
                    table.CheckConstraint("ck_price_list_items_service_code", "char_length(btrim(service_code)) BETWEEN 2 AND 50");
                    table.CheckConstraint("ck_price_list_items_service_name", "char_length(btrim(service_name)) BETWEEN 2 AND 250");
                    table.CheckConstraint("ck_price_list_items_unit", "unit_of_measure IN ('CONTAINER', 'TON', 'TRIP', 'STORAGE_DAY', 'EQUIPMENT_HOUR')");
                    table.CheckConstraint("ck_price_list_items_unit_price", "unit_price > 0");
                    table.CheckConstraint("ck_price_list_items_vat_rate", "vat_rate >= 0 AND vat_rate <= 100");
                    table.ForeignKey(
                        name: "FK_price_list_items_price_lists_price_list_id",
                        column: x => x.price_list_id,
                        principalTable: "price_lists",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "actual_volume_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    actual_volume_record_id = table.Column<Guid>(type: "uuid", nullable: false),
                    service_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    service_name = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    service_category = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    unit_of_measure = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    operation_date = table.Column<DateOnly>(type: "date", nullable: true),
                    reference_no = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    price_list_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_actual_volume_items", x => x.id);
                    table.CheckConstraint("ck_actual_volume_items_quantity", "quantity > 0");
                    table.CheckConstraint("ck_actual_volume_items_service_category", "service_category IN ('CONTAINER_OPS', 'TRANSPORT', 'WAREHOUSING', 'HANDLING')");
                    table.CheckConstraint("ck_actual_volume_items_service_code", "char_length(btrim(service_code)) BETWEEN 2 AND 50");
                    table.CheckConstraint("ck_actual_volume_items_service_name", "char_length(btrim(service_name)) BETWEEN 2 AND 250");
                    table.CheckConstraint("ck_actual_volume_items_unit", "unit_of_measure IN ('CONTAINER', 'TON', 'TRIP', 'STORAGE_DAY', 'EQUIPMENT_HOUR')");
                    table.ForeignKey(
                        name: "FK_actual_volume_items_actual_volume_records_actual_volume_rec~",
                        column: x => x.actual_volume_record_id,
                        principalTable: "actual_volume_records",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_actual_volume_items_price_list_items_price_list_item_id",
                        column: x => x.price_list_item_id,
                        principalTable: "price_list_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.InsertData(
                table: "workflow_definitions",
                columns: new[] { "id", "created_at", "created_by", "description", "document_type_id", "is_active", "name", "updated_at", "version" },
                values: new object[,]
                {
                    { new Guid("44444444-4444-4444-4444-444444444402"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), "QT-001 | Quản trị hệ thống", "Quy trình 2 bước mặc định: Phòng Kế toán kiểm tra đơn giá, sau đó Ban Giám đốc phê duyệt.", new Guid("33333333-3333-3333-3333-333333333303"), true, "Quy trình phê duyệt bảng giá dịch vụ tiêu chuẩn", null, 1 },
                    { new Guid("44444444-4444-4444-4444-444444444403"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), "QT-001 | Quản trị hệ thống", "Quy trình 2 bước mặc định: Phòng Khai thác đối chiếu sản lượng, sau đó Ban Giám đốc phê duyệt.", new Guid("33333333-3333-3333-3333-333333333304"), true, "Quy trình phê duyệt bảng thanh toán tiêu chuẩn", null, 1 },
                    { new Guid("44444444-4444-4444-4444-444444444404"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), "QT-001 | Quản trị hệ thống", "Quy trình 2 bước mặc định: Phòng Pháp chế rà soát điều khoản phụ lục, sau đó Ban Giám đốc phê duyệt.", new Guid("33333333-3333-3333-3333-333333333302"), true, "Quy trình phê duyệt phụ lục hợp đồng tiêu chuẩn", null, 1 }
                });

            migrationBuilder.InsertData(
                table: "workflow_step_definitions",
                columns: new[] { "id", "allow_reassign", "created_at", "default_assignee_user_id", "required_role", "step_name", "step_order", "workflow_definition_id" },
                values: new object[,]
                {
                    { new Guid("55555555-5555-5555-5555-555555555503"), true, new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("22222222-2222-2222-2222-222222222204"), "Accounting", "Kiểm tra đơn giá Kế toán", 1, new Guid("44444444-4444-4444-4444-444444444402") },
                    { new Guid("55555555-5555-5555-5555-555555555504"), true, new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("22222222-2222-2222-2222-222222222206"), "Management", "Phê duyệt Ban Giám đốc", 2, new Guid("44444444-4444-4444-4444-444444444402") },
                    { new Guid("55555555-5555-5555-5555-555555555505"), true, new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("22222222-2222-2222-2222-222222222203"), "Operations", "Đối chiếu sản lượng Khai thác", 1, new Guid("44444444-4444-4444-4444-444444444403") },
                    { new Guid("55555555-5555-5555-5555-555555555506"), true, new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("22222222-2222-2222-2222-222222222206"), "Management", "Phê duyệt Ban Giám đốc", 2, new Guid("44444444-4444-4444-4444-444444444403") },
                    { new Guid("55555555-5555-5555-5555-555555555507"), true, new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("22222222-2222-2222-2222-222222222205"), "Legal", "Rà soát pháp chế", 1, new Guid("44444444-4444-4444-4444-444444444404") },
                    { new Guid("55555555-5555-5555-5555-555555555508"), true, new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("22222222-2222-2222-2222-222222222206"), "Management", "Phê duyệt Ban Giám đốc", 2, new Guid("44444444-4444-4444-4444-444444444404") }
                });

            migrationBuilder.CreateIndex(
                name: "IX_actual_volume_items_price_list_item_id",
                table: "actual_volume_items",
                column: "price_list_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_actual_volume_items_record_id",
                table: "actual_volume_items",
                column: "actual_volume_record_id");

            migrationBuilder.CreateIndex(
                name: "ix_actual_volume_records_customer_status",
                table: "actual_volume_records",
                columns: new[] { "customer_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_actual_volume_records_period_status",
                table: "actual_volume_records",
                columns: new[] { "billing_period", "status" });

            migrationBuilder.CreateIndex(
                name: "ux_actual_volume_records_code",
                table: "actual_volume_records",
                column: "volume_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_actual_volume_records_contract_period",
                table: "actual_volume_records",
                columns: new[] { "contract_id", "billing_period" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_price_list_items_price_list_service_code",
                table: "price_list_items",
                columns: new[] { "price_list_id", "service_code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_price_lists_contract_status",
                table: "price_lists",
                columns: new[] { "contract_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_price_lists_customer_status",
                table: "price_lists",
                columns: new[] { "customer_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_price_lists_lifecycle",
                table: "price_lists",
                columns: new[] { "status", "valid_from", "valid_to" });

            migrationBuilder.CreateIndex(
                name: "IX_price_lists_parent_price_list_id",
                table: "price_lists",
                column: "parent_price_list_id");

            migrationBuilder.CreateIndex(
                name: "ux_price_lists_code",
                table: "price_lists",
                column: "price_list_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_price_lists_root_version",
                table: "price_lists",
                columns: new[] { "root_price_list_id", "version_number" },
                unique: true);

            // PRC-03: Chống chồng lấn khoảng thời gian hiệu lực bảng giá Effective ở tầng CSDL PostgreSQL
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS btree_gist;");
            migrationBuilder.Sql(@"
                ALTER TABLE price_lists
                ADD CONSTRAINT ex_price_lists_no_overlapping_effective
                EXCLUDE USING gist (
                    customer_id WITH =,
                    COALESCE(contract_id, '00000000-0000-0000-0000-000000000000'::uuid) WITH =,
                    service_category WITH =,
                    daterange(valid_from, valid_to, '[]') WITH &&
                )
                WHERE (status = 'Effective');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE price_lists DROP CONSTRAINT IF EXISTS ex_price_lists_no_overlapping_effective;");

            migrationBuilder.DropTable(
                name: "actual_volume_items");

            migrationBuilder.DropTable(
                name: "actual_volume_records");

            migrationBuilder.DropTable(
                name: "price_list_items");

            migrationBuilder.DropTable(
                name: "price_lists");

            migrationBuilder.DeleteData(
                table: "workflow_step_definitions",
                keyColumn: "id",
                keyValue: new Guid("55555555-5555-5555-5555-555555555503"));

            migrationBuilder.DeleteData(
                table: "workflow_step_definitions",
                keyColumn: "id",
                keyValue: new Guid("55555555-5555-5555-5555-555555555504"));

            migrationBuilder.DeleteData(
                table: "workflow_step_definitions",
                keyColumn: "id",
                keyValue: new Guid("55555555-5555-5555-5555-555555555505"));

            migrationBuilder.DeleteData(
                table: "workflow_step_definitions",
                keyColumn: "id",
                keyValue: new Guid("55555555-5555-5555-5555-555555555506"));

            migrationBuilder.DeleteData(
                table: "workflow_step_definitions",
                keyColumn: "id",
                keyValue: new Guid("55555555-5555-5555-5555-555555555507"));

            migrationBuilder.DeleteData(
                table: "workflow_step_definitions",
                keyColumn: "id",
                keyValue: new Guid("55555555-5555-5555-5555-555555555508"));

            migrationBuilder.DeleteData(
                table: "workflow_definitions",
                keyColumn: "id",
                keyValue: new Guid("44444444-4444-4444-4444-444444444402"));

            migrationBuilder.DeleteData(
                table: "workflow_definitions",
                keyColumn: "id",
                keyValue: new Guid("44444444-4444-4444-4444-444444444403"));

            migrationBuilder.DeleteData(
                table: "workflow_definitions",
                keyColumn: "id",
                keyValue: new Guid("44444444-4444-4444-4444-444444444404"));
        }
    }
}
