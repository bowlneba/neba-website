using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Neba.Api.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddTaxReportingEarnings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "results_recorded_at_utc",
                schema: "app",
                table: "tournaments",
                type: "timestamp with time zone",
                nullable: true);

            // Backfill: every Completed (1) or Truncated (2) tournament that already has results counts as recorded
            // now. Their skipped rows stay unknown (no re-sync of old tournaments).
            // Safe to run twice.
            migrationBuilder.Sql(
                """
                UPDATE app.tournaments AS t
                SET results_recorded_at_utc = now()
                WHERE t.results_recorded_at_utc IS NULL
                  AND t.status IN (1, 2)
                  AND EXISTS (SELECT 1 FROM app.tournament_results AS r WHERE r.tournament_id = t.id);
                """);

            migrationBuilder.CreateTable(
                name: "tax_reporting_thresholds",
                schema: "financial",
                columns: table => new
                {
                    tax_year = table.Column<int>(type: "integer", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tax_reporting_thresholds", x => x.tax_year);
                    table.CheckConstraint("ck_tax_reporting_thresholds_amount_positive", "amount > 0");
                    table.CheckConstraint("ck_tax_reporting_thresholds_tax_year_range", "tax_year BETWEEN 2000 AND 2100");
                });

            migrationBuilder.CreateTable(
                name: "skipped_tournament_results",
                schema: "app",
                columns: table => new
                {
                    tournament_id = table.Column<int>(type: "integer", nullable: false),
                    legacy_bowler_id = table.Column<int>(type: "integer", nullable: false),
                    reason = table.Column<int>(type: "integer", nullable: false),
                    row_count = table.Column<int>(type: "integer", nullable: false),
                    software_prize_money = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                    error_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_skipped_tournament_results", x => new { x.tournament_id, x.legacy_bowler_id });
                    table.CheckConstraint("ck_skipped_tournament_results_prize_money_not_negative", "software_prize_money >= 0");
                    table.CheckConstraint("ck_skipped_tournament_results_row_count_positive", "row_count > 0");
                    table.ForeignKey(
                        name: "fk_skipped_tournament_results_tournaments_tournament_id",
                        column: x => x.tournament_id,
                        principalSchema: "app",
                        principalTable: "tournaments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "financial",
                table: "tax_reporting_thresholds",
                columns: new[] { "tax_year", "amount" },
                values: new object[,]
                {
                    { 2025, 600m },
                    { 2026, 2000m }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "tax_reporting_thresholds",
                schema: "financial");

            migrationBuilder.DropTable(
                name: "skipped_tournament_results",
                schema: "app");

            migrationBuilder.DropColumn(
                name: "results_recorded_at_utc",
                schema: "app",
                table: "tournaments");
        }
    }
}
