using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sinyalio.Migrations
{
    /// <inheritdoc />
    public partial class AddPublishFirst : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "flag_count",
                schema: "sinyalio",
                table: "moderation_cases",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "priority",
                schema: "sinyalio",
                table: "moderation_cases",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Normal");

            migrationBuilder.AddColumn<int>(
                name: "reasons",
                schema: "sinyalio",
                table: "moderation_cases",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "moderation_standings",
                schema: "sinyalio",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    removal_count = table.Column<int>(type: "integer", nullable: false),
                    on_probation = table.Column<bool>(type: "boolean", nullable: false),
                    extra_properties = table.Column<string>(type: "text", nullable: false),
                    concurrency_stamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_moderation_standings", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_moderation_standings_on_probation",
                schema: "sinyalio",
                table: "moderation_standings",
                column: "on_probation",
                filter: "on_probation");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "moderation_standings",
                schema: "sinyalio");

            migrationBuilder.DropColumn(
                name: "flag_count",
                schema: "sinyalio",
                table: "moderation_cases");

            migrationBuilder.DropColumn(
                name: "priority",
                schema: "sinyalio",
                table: "moderation_cases");

            migrationBuilder.DropColumn(
                name: "reasons",
                schema: "sinyalio",
                table: "moderation_cases");
        }
    }
}
