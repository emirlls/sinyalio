using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sinyalio.Migrations
{
    /// <inheritdoc />
    public partial class AddReportFlags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "report_flags",
                schema: "sinyalio",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    report_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reason = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    flagged_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_report_flags", x => x.id);
                    table.ForeignKey(
                        name: "fk_report_flags_reports_report_id",
                        column: x => x.report_id,
                        principalSchema: "sinyalio",
                        principalTable: "reports",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_report_flags_report_id_user_id",
                schema: "sinyalio",
                table: "report_flags",
                columns: new[] { "report_id", "user_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "report_flags",
                schema: "sinyalio");
        }
    }
}
