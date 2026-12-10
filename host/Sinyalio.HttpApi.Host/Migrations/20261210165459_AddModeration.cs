using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sinyalio.Migrations
{
    /// <inheritdoc />
    public partial class AddModeration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "moderation_note",
                schema: "sinyalio",
                table: "reports",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "moderation_reason",
                schema: "sinyalio",
                table: "reports",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "moderation_cases",
                schema: "sinyalio",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    report_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    decision = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    reason = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    resolved_by = table.Column<Guid>(type: "uuid", nullable: true),
                    resolved_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    extra_properties = table.Column<string>(type: "text", nullable: false),
                    concurrency_stamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    creation_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_moderation_cases", x => x.id);
                    table.ForeignKey(
                        name: "fk_moderation_cases_reports_report_id",
                        column: x => x.report_id,
                        principalSchema: "sinyalio",
                        principalTable: "reports",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_moderation_cases_open_report_id",
                schema: "sinyalio",
                table: "moderation_cases",
                column: "report_id",
                unique: true,
                filter: "status = 'Open'");

            migrationBuilder.CreateIndex(
                name: "ix_moderation_cases_report_id_creation_time",
                schema: "sinyalio",
                table: "moderation_cases",
                columns: new[] { "report_id", "creation_time" });

            migrationBuilder.CreateIndex(
                name: "ix_moderation_cases_status_creation_time",
                schema: "sinyalio",
                table: "moderation_cases",
                columns: new[] { "status", "creation_time" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "moderation_cases",
                schema: "sinyalio");

            migrationBuilder.DropColumn(
                name: "moderation_note",
                schema: "sinyalio",
                table: "reports");

            migrationBuilder.DropColumn(
                name: "moderation_reason",
                schema: "sinyalio",
                table: "reports");
        }
    }
}
