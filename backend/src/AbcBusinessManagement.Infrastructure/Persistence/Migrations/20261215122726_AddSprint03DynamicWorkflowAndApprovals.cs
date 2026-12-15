using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AbcBusinessManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSprint03DynamicWorkflowAndApprovals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "document_types",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    code_prefix = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    requires_approval = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    requires_esign = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_document_types", x => x.id);
                    table.CheckConstraint("ck_document_types_code", "char_length(btrim(code)) BETWEEN 2 AND 50");
                    table.CheckConstraint("ck_document_types_code_prefix", "char_length(btrim(code_prefix)) BETWEEN 1 AND 20");
                });

            migrationBuilder.CreateTable(
                name: "workflow_definitions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_workflow_definitions", x => x.id);
                    table.CheckConstraint("ck_workflow_definitions_version", "version >= 1");
                    table.ForeignKey(
                        name: "FK_workflow_definitions_document_types_document_type_id",
                        column: x => x.document_type_id,
                        principalTable: "document_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "workflow_instances",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_type_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    document_id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    document_title = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    workflow_definition_id = table.Column<Guid>(type: "uuid", nullable: false),
                    workflow_definition_version = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "InProgress"),
                    current_step_order = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    submitted_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    submitted_by_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    submitted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    completed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    idempotency_key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_workflow_instances", x => x.id);
                    table.CheckConstraint("ck_workflow_instances_current_step_order", "current_step_order >= 1");
                    table.CheckConstraint("ck_workflow_instances_status", "status IN ('InProgress', 'Approved', 'Rejected', 'RevisionRequested', 'Cancelled')");
                    table.ForeignKey(
                        name: "FK_workflow_instances_users_submitted_by_user_id",
                        column: x => x.submitted_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_workflow_instances_workflow_definitions_workflow_definition~",
                        column: x => x.workflow_definition_id,
                        principalTable: "workflow_definitions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "workflow_step_definitions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    workflow_definition_id = table.Column<Guid>(type: "uuid", nullable: false),
                    step_order = table.Column<int>(type: "integer", nullable: false),
                    step_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    required_role = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    default_assignee_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    allow_reassign = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_workflow_step_definitions", x => x.id);
                    table.CheckConstraint("ck_workflow_step_definitions_order", "step_order >= 1");
                    table.CheckConstraint("ck_workflow_step_definitions_role", "required_role IN ('Sales', 'Operations', 'Accounting', 'Legal', 'Management', 'Admin')");
                    table.ForeignKey(
                        name: "FK_workflow_step_definitions_users_default_assignee_user_id",
                        column: x => x.default_assignee_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_workflow_step_definitions_workflow_definitions_workflow_def~",
                        column: x => x.workflow_definition_id,
                        principalTable: "workflow_definitions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "workflow_step_instances",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    workflow_instance_id = table.Column<Guid>(type: "uuid", nullable: false),
                    step_order = table.Column<int>(type: "integer", nullable: false),
                    step_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    required_role = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    assignee_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    assignee_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "Pending"),
                    decision = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    comment = table.Column<string>(type: "text", nullable: true),
                    acted_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    acted_by_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    acted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_workflow_step_instances", x => x.id);
                    table.CheckConstraint("ck_workflow_step_instances_order", "step_order >= 1");
                    table.CheckConstraint("ck_workflow_step_instances_role", "required_role IN ('Sales', 'Operations', 'Accounting', 'Legal', 'Management', 'Admin')");
                    table.CheckConstraint("ck_workflow_step_instances_status", "status IN ('Pending', 'InProgress', 'Approved', 'Rejected', 'RevisionRequested', 'Skipped')");
                    table.ForeignKey(
                        name: "FK_workflow_step_instances_users_acted_by_user_id",
                        column: x => x.acted_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_workflow_step_instances_users_assignee_user_id",
                        column: x => x.assignee_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_workflow_step_instances_workflow_instances_workflow_instanc~",
                        column: x => x.workflow_instance_id,
                        principalTable: "workflow_instances",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "document_types",
                columns: new[] { "id", "code", "code_prefix", "created_at", "description", "is_active", "name", "requires_approval", "requires_esign", "updated_at" },
                values: new object[,]
                {
                    { new Guid("33333333-3333-3333-3333-333333333301"), "CONTRACT", "HD", new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), "Hợp đồng cung cấp dịch vụ vận tải, kho bãi, bốc xếp và khai thác cảng.", true, "Hợp đồng dịch vụ", true, true, null },
                    { new Guid("33333333-3333-3333-3333-333333333302"), "ADDENDUM", "PL", new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), "Phụ lục điều chỉnh đơn giá, gia hạn hoặc bổ sung điều khoản của hợp đồng đang hiệu lực.", true, "Phụ lục hợp đồng", true, true, null }
                });

            migrationBuilder.InsertData(
                table: "document_types",
                columns: new[] { "id", "code", "code_prefix", "created_at", "description", "is_active", "name", "requires_approval", "updated_at" },
                values: new object[] { new Guid("33333333-3333-3333-3333-333333333303"), "PRICE_LIST", "BG", new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), "Bảng giá cước dịch vụ áp dụng theo khách hàng, hợp đồng và thời gian hiệu lực.", true, "Bảng giá dịch vụ", true, null });

            migrationBuilder.InsertData(
                table: "document_types",
                columns: new[] { "id", "code", "code_prefix", "created_at", "description", "is_active", "name", "requires_approval", "requires_esign", "updated_at" },
                values: new object[] { new Guid("33333333-3333-3333-3333-333333333304"), "PAYMENT_STATEMENT", "BTT", new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), "Bảng tính phí và đối chiếu thanh toán theo kỳ dựa trên hợp đồng, bảng giá và sản lượng thực tế.", true, "Bảng thanh toán", true, true, null });

            migrationBuilder.InsertData(
                table: "users",
                columns: new[] { "id", "created_at", "department", "email", "employee_code", "full_name", "password_hash", "role", "status", "updated_at", "username" },
                values: new object[] { new Guid("22222222-2222-2222-2222-222222222207"), new DateTime(2026, 11, 6, 0, 0, 0, 0, DateTimeKind.Utc), "Ban Giám đốc", "lan.nguyen@abclogistics.vn", "BGD-002", "Nguyễn Thị Lan", "AQAAAAIAAYagAAAAEFrrig5DlfhUcBNN0HK6Yc7Uzhd1+4uLVYsaSodXzH4IrjitoHh000Mr8s72z73F7A==", "Management", "Active", null, "lan.nguyen" });

            migrationBuilder.InsertData(
                table: "workflow_definitions",
                columns: new[] { "id", "created_at", "created_by", "description", "document_type_id", "is_active", "name", "updated_at", "version" },
                values: new object[] { new Guid("44444444-4444-4444-4444-444444444401"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), "QT-001 | Quản trị hệ thống", "Quy trình 2 bước mặc định: Phòng Pháp chế rà soát điều khoản, sau đó Ban Giám đốc phê duyệt.", new Guid("33333333-3333-3333-3333-333333333301"), true, "Quy trình phê duyệt hợp đồng tiêu chuẩn", null, 1 });

            migrationBuilder.InsertData(
                table: "workflow_step_definitions",
                columns: new[] { "id", "allow_reassign", "created_at", "default_assignee_user_id", "required_role", "step_name", "step_order", "workflow_definition_id" },
                values: new object[,]
                {
                    { new Guid("55555555-5555-5555-5555-555555555501"), true, new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("22222222-2222-2222-2222-222222222205"), "Legal", "Rà soát pháp chế", 1, new Guid("44444444-4444-4444-4444-444444444401") },
                    { new Guid("55555555-5555-5555-5555-555555555502"), true, new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("22222222-2222-2222-2222-222222222206"), "Management", "Phê duyệt Ban Giám đốc", 2, new Guid("44444444-4444-4444-4444-444444444401") }
                });

            migrationBuilder.CreateIndex(
                name: "ux_document_types_code",
                table: "document_types",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_workflow_definitions_active_doc_type",
                table: "workflow_definitions",
                column: "document_type_id",
                unique: true,
                filter: "is_active = true");

            migrationBuilder.CreateIndex(
                name: "ux_workflow_definitions_doc_type_version",
                table: "workflow_definitions",
                columns: new[] { "document_type_id", "version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_workflow_instances_document",
                table: "workflow_instances",
                columns: new[] { "document_type_code", "document_id", "submitted_at" });

            migrationBuilder.CreateIndex(
                name: "IX_workflow_instances_submitted_by_user_id",
                table: "workflow_instances",
                column: "submitted_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_workflow_instances_workflow_definition_id",
                table: "workflow_instances",
                column: "workflow_definition_id");

            migrationBuilder.CreateIndex(
                name: "ux_workflow_instances_active_document",
                table: "workflow_instances",
                columns: new[] { "document_type_code", "document_id" },
                unique: true,
                filter: "status = 'InProgress'");

            migrationBuilder.CreateIndex(
                name: "ux_workflow_instances_idempotency",
                table: "workflow_instances",
                columns: new[] { "document_type_code", "document_id", "idempotency_key" },
                unique: true,
                filter: "idempotency_key IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_workflow_step_definitions_default_assignee_user_id",
                table: "workflow_step_definitions",
                column: "default_assignee_user_id");

            migrationBuilder.CreateIndex(
                name: "ux_workflow_step_definitions_order",
                table: "workflow_step_definitions",
                columns: new[] { "workflow_definition_id", "step_order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_workflow_step_instances_acted_by_user_id",
                table: "workflow_step_instances",
                column: "acted_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_workflow_step_instances_assignee_status",
                table: "workflow_step_instances",
                columns: new[] { "assignee_user_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ux_workflow_step_instances_order",
                table: "workflow_step_instances",
                columns: new[] { "workflow_instance_id", "step_order" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "workflow_step_definitions");

            migrationBuilder.DropTable(
                name: "workflow_step_instances");

            migrationBuilder.DropTable(
                name: "workflow_instances");

            migrationBuilder.DropTable(
                name: "workflow_definitions");

            migrationBuilder.DropTable(
                name: "document_types");

            migrationBuilder.DeleteData(
                table: "users",
                keyColumn: "id",
                keyValue: new Guid("22222222-2222-2222-2222-222222222207"));
        }
    }
}
