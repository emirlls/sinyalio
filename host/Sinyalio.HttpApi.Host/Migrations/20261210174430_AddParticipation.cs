using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sinyalio.Migrations
{
    /// <inheritdoc />
    public partial class AddParticipation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "confirmation_count",
                schema: "sinyalio",
                table: "signals",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "resolved_vote_count",
                schema: "sinyalio",
                table: "signals",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "notification_preferences",
                schema: "sinyalio",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    email_enabled = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_notification_preferences", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "notifications",
                schema: "sinyalio",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    subject_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subject = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    signal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    signal_status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    read_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    email_status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    email_attempts = table.Column<int>(type: "integer", nullable: false),
                    creation_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_notifications", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "signal_confirmations",
                schema: "sinyalio",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    signal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    observed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_modification_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    creation_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_signal_confirmations", x => x.id);
                    table.ForeignKey(
                        name: "fk_signal_confirmations_signals_signal_id",
                        column: x => x.signal_id,
                        principalSchema: "sinyalio",
                        principalTable: "signals",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "signal_follows",
                schema: "sinyalio",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    signal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    creation_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_signal_follows", x => x.id);
                    table.ForeignKey(
                        name: "fk_signal_follows_signals_signal_id",
                        column: x => x.signal_id,
                        principalSchema: "sinyalio",
                        principalTable: "signals",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_notifications_pending_email",
                schema: "sinyalio",
                table: "notifications",
                column: "creation_time",
                filter: "email_status = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "ix_notifications_user_id_creation_time",
                schema: "sinyalio",
                table: "notifications",
                columns: new[] { "user_id", "creation_time" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ix_signal_confirmations_signal_id_user_id",
                schema: "sinyalio",
                table: "signal_confirmations",
                columns: new[] { "signal_id", "user_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_signal_confirmations_user_id",
                schema: "sinyalio",
                table: "signal_confirmations",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_signal_follows_signal_id_user_id",
                schema: "sinyalio",
                table: "signal_follows",
                columns: new[] { "signal_id", "user_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_signal_follows_user_id",
                schema: "sinyalio",
                table: "signal_follows",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "notification_preferences",
                schema: "sinyalio");

            migrationBuilder.DropTable(
                name: "notifications",
                schema: "sinyalio");

            migrationBuilder.DropTable(
                name: "signal_confirmations",
                schema: "sinyalio");

            migrationBuilder.DropTable(
                name: "signal_follows",
                schema: "sinyalio");

            migrationBuilder.DropColumn(
                name: "confirmation_count",
                schema: "sinyalio",
                table: "signals");

            migrationBuilder.DropColumn(
                name: "resolved_vote_count",
                schema: "sinyalio",
                table: "signals");
        }
    }
}
