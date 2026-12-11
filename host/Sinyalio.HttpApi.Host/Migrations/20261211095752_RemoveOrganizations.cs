using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sinyalio.Migrations
{
    /// <inheritdoc />
    public partial class RemoveOrganizations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The app has no organizations any more: their events, permission grants and tenants go with the tables.
            migrationBuilder.Sql("DELETE FROM signal_events WHERE type = 'InstitutionStatusChanged';");
            migrationBuilder.Sql(
                "DELETE FROM permission_grants WHERE tenant_id IS NOT NULL OR name LIKE 'Sinyalio.Organization%' OR name LIKE 'Sinyalio.InstitutionAction%';");
            migrationBuilder.Sql(
                "DELETE FROM permissions WHERE name LIKE 'Sinyalio.Organization%' OR name LIKE 'Sinyalio.InstitutionAction%';");
            migrationBuilder.Sql(
                "DELETE FROM permission_groups WHERE name LIKE 'Sinyalio.Organization%' OR name = 'Sinyalio.InstitutionActions';");
            migrationBuilder.Sql("DELETE FROM tenant_connection_strings; DELETE FROM tenants;");

            migrationBuilder.DropTable(
                name: "institution_actions",
                schema: "sinyalio");

            migrationBuilder.DropTable(
                name: "organization_area_scopes",
                schema: "sinyalio");

            migrationBuilder.DropTable(
                name: "organization_exports",
                schema: "sinyalio");

            migrationBuilder.DropTable(
                name: "organization_memberships",
                schema: "sinyalio");

            migrationBuilder.DropTable(
                name: "organizations",
                schema: "sinyalio");

            migrationBuilder.DropColumn(
                name: "institution_status",
                schema: "sinyalio",
                table: "signals");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "institution_status",
                schema: "sinyalio",
                table: "signals",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "institution_actions",
                schema: "sinyalio",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    concurrency_stamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    creation_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<Guid>(type: "uuid", nullable: true),
                    extra_properties = table.Column<string>(type: "text", nullable: false),
                    internal_note = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    public_summary = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    signal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_institution_actions", x => x.id);
                    table.ForeignKey(
                        name: "fk_institution_actions_signals_signal_id",
                        column: x => x.signal_id,
                        principalSchema: "sinyalio",
                        principalTable: "signals",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "organization_area_scopes",
                schema: "sinyalio",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    area_id = table.Column<Guid>(type: "uuid", nullable: false),
                    creation_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_organization_area_scopes", x => x.id);
                    table.ForeignKey(
                        name: "fk_organization_area_scopes_areas_area_id",
                        column: x => x.area_id,
                        principalSchema: "sinyalio",
                        principalTable: "areas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organization_exports",
                schema: "sinyalio",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    creation_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<Guid>(type: "uuid", nullable: true),
                    filter = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                    row_count = table.Column<int>(type: "integer", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_organization_exports", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "organization_memberships",
                schema: "sinyalio",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    concurrency_stamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    creation_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<Guid>(type: "uuid", nullable: true),
                    deleter_id = table.Column<Guid>(type: "uuid", nullable: true),
                    deletion_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    extra_properties = table.Column<string>(type: "text", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    last_modification_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<Guid>(type: "uuid", nullable: true),
                    role = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_organization_memberships", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "organizations",
                schema: "sinyalio",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    concurrency_stamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    creation_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<Guid>(type: "uuid", nullable: true),
                    deleter_id = table.Column<Guid>(type: "uuid", nullable: true),
                    deletion_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    extra_properties = table.Column<string>(type: "text", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    last_modification_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<Guid>(type: "uuid", nullable: true),
                    name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_organizations", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_institution_actions_signal_id_creation_time",
                schema: "sinyalio",
                table: "institution_actions",
                columns: new[] { "signal_id", "creation_time" });

            migrationBuilder.CreateIndex(
                name: "ix_organization_area_scopes_area_id",
                schema: "sinyalio",
                table: "organization_area_scopes",
                column: "area_id");

            migrationBuilder.CreateIndex(
                name: "ix_organization_area_scopes_tenant_id_area_id",
                schema: "sinyalio",
                table: "organization_area_scopes",
                columns: new[] { "tenant_id", "area_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_organization_exports_tenant_id_creation_time",
                schema: "sinyalio",
                table: "organization_exports",
                columns: new[] { "tenant_id", "creation_time" });

            migrationBuilder.CreateIndex(
                name: "ix_organization_memberships_tenant_id_user_id",
                schema: "sinyalio",
                table: "organization_memberships",
                columns: new[] { "tenant_id", "user_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_organization_memberships_user_id",
                schema: "sinyalio",
                table: "organization_memberships",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_organizations_tenant_id",
                schema: "sinyalio",
                table: "organizations",
                column: "tenant_id",
                unique: true);
        }
    }
}
