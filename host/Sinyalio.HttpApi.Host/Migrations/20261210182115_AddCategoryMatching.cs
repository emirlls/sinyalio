using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sinyalio.Migrations
{
    /// <inheritdoc />
    public partial class AddCategoryMatching : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "match_radius_meters",
                schema: "sinyalio",
                table: "categories",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "match_window_days",
                schema: "sinyalio",
                table: "categories",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "match_radius_meters",
                schema: "sinyalio",
                table: "categories");

            migrationBuilder.DropColumn(
                name: "match_window_days",
                schema: "sinyalio",
                table: "categories");
        }
    }
}
