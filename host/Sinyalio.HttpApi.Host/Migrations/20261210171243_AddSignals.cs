using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;

#nullable disable

namespace Sinyalio.Migrations
{
    /// <inheritdoc />
    public partial class AddSignals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "signals",
                schema: "sinyalio",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    summary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    category_id = table.Column<Guid>(type: "uuid", nullable: false),
                    center = table.Column<Point>(type: "geometry(Point,4326)", nullable: false),
                    area_id = table.Column<Guid>(type: "uuid", nullable: false),
                    first_observed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_observed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    report_count = table.Column<int>(type: "integer", nullable: false),
                    contributor_count = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    institution_status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    is_published = table.Column<bool>(type: "boolean", nullable: false),
                    last_calculated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    extra_properties = table.Column<string>(type: "text", nullable: false),
                    concurrency_stamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    creation_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<Guid>(type: "uuid", nullable: true),
                    last_modification_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_signals", x => x.id);
                    table.ForeignKey(
                        name: "fk_signals_areas_area_id",
                        column: x => x.area_id,
                        principalSchema: "sinyalio",
                        principalTable: "areas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_signals_categories_category_id",
                        column: x => x.category_id,
                        principalSchema: "sinyalio",
                        principalTable: "categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "signal_events",
                schema: "sinyalio",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    signal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    report_id = table.Column<Guid>(type: "uuid", nullable: true),
                    actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    occurred_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_signal_events", x => x.id);
                    table.ForeignKey(
                        name: "fk_signal_events_signals_signal_id",
                        column: x => x.signal_id,
                        principalSchema: "sinyalio",
                        principalTable: "signals",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "signal_reports",
                schema: "sinyalio",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    signal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    report_id = table.Column<Guid>(type: "uuid", nullable: false),
                    link_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    match_score = table.Column<double>(type: "double precision", nullable: true),
                    linked_by = table.Column<Guid>(type: "uuid", nullable: true),
                    linked_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    unlinked_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_signal_reports", x => x.id);
                    table.ForeignKey(
                        name: "fk_signal_reports_reports_report_id",
                        column: x => x.report_id,
                        principalSchema: "sinyalio",
                        principalTable: "reports",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_signal_reports_signals_signal_id",
                        column: x => x.signal_id,
                        principalSchema: "sinyalio",
                        principalTable: "signals",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_signal_events_signal_id_occurred_at",
                schema: "sinyalio",
                table: "signal_events",
                columns: new[] { "signal_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "ix_signal_reports_active_report_id",
                schema: "sinyalio",
                table: "signal_reports",
                column: "report_id",
                unique: true,
                filter: "is_active");

            migrationBuilder.CreateIndex(
                name: "ix_signal_reports_signal_id_is_active",
                schema: "sinyalio",
                table: "signal_reports",
                columns: new[] { "signal_id", "is_active" });

            migrationBuilder.CreateIndex(
                name: "ix_signals_area_id",
                schema: "sinyalio",
                table: "signals",
                column: "area_id");

            migrationBuilder.CreateIndex(
                name: "ix_signals_category_id_last_observed_at",
                schema: "sinyalio",
                table: "signals",
                columns: new[] { "category_id", "last_observed_at" });

            migrationBuilder.CreateIndex(
                name: "ix_signals_center",
                schema: "sinyalio",
                table: "signals",
                column: "center")
                .Annotation("Npgsql:IndexMethod", "gist");

            migrationBuilder.CreateIndex(
                name: "ix_signals_is_published_last_observed_at",
                schema: "sinyalio",
                table: "signals",
                columns: new[] { "is_published", "last_observed_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "signal_events",
                schema: "sinyalio");

            migrationBuilder.DropTable(
                name: "signal_reports",
                schema: "sinyalio");

            migrationBuilder.DropTable(
                name: "signals",
                schema: "sinyalio");
        }
    }
}
