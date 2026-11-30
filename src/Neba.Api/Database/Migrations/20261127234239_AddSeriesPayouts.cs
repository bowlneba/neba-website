using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Neba.Api.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddSeriesPayouts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "computed_position",
                schema: "app",
                table: "series_positions",
                type: "integer",
                nullable: true);

            // Backfill: no replacement exists yet, so every stored position is the computed one.
            migrationBuilder.Sql(
                """
                UPDATE app.series_positions
                SET computed_position = position
                WHERE computed_position IS NULL;
                """);

            migrationBuilder.AlterColumn<int>(
                name: "computed_position",
                schema: "app",
                table: "series_positions",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "finale_position",
                schema: "app",
                table: "series_positions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "finale_official_at_utc",
                schema: "app",
                table: "series",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "series_payouts",
                schema: "app",
                columns: table => new
                {
                    position = table.Column<int>(type: "integer", nullable: false),
                    series_id = table.Column<int>(type: "integer", nullable: false),
                    bowler_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(7,2)", precision: 7, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_series_payouts", x => new { x.series_id, x.position });
                    table.CheckConstraint("ck_series_payouts_amount_not_negative", "amount >= 0");
                    table.CheckConstraint("ck_series_payouts_position_positive", "position > 0");
                    table.ForeignKey(
                        name: "fk_series_payouts_bowlers_bowler_id",
                        column: x => x.bowler_id,
                        principalSchema: "app",
                        principalTable: "bowlers",
                        principalColumn: "domain_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_series_payouts_series_series_id",
                        column: x => x.series_id,
                        principalSchema: "app",
                        principalTable: "series",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "series_prizes",
                schema: "app",
                columns: table => new
                {
                    position = table.Column<int>(type: "integer", nullable: false),
                    series_id = table.Column<int>(type: "integer", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(7,2)", precision: 7, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_series_prizes", x => new { x.series_id, x.position });
                    table.CheckConstraint("ck_series_prizes_amount_not_negative", "amount >= 0");
                    table.CheckConstraint("ck_series_prizes_position_positive", "position > 0");
                    table.ForeignKey(
                        name: "fk_series_prizes_series_series_id",
                        column: x => x.series_id,
                        principalSchema: "app",
                        principalTable: "series",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_series_positions_computed_position_positive",
                schema: "app",
                table: "series_positions",
                sql: "computed_position > 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_series_positions_finale_position",
                schema: "app",
                table: "series_positions",
                sql: "finale_position IS NULL OR (finale_position > 0 AND is_finalist IS TRUE)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_series_finale_official_requires_finale",
                schema: "app",
                table: "series",
                sql: "finale_official_at_utc IS NULL OR finale_finalist_count IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_series_payouts_bowler_id",
                schema: "app",
                table: "series_payouts",
                column: "bowler_id");

            migrationBuilder.CreateIndex(
                name: "ix_series_payouts_series_id_bowler_id",
                schema: "app",
                table: "series_payouts",
                columns: new[] { "series_id", "bowler_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "series_payouts",
                schema: "app");

            migrationBuilder.DropTable(
                name: "series_prizes",
                schema: "app");

            migrationBuilder.DropCheckConstraint(
                name: "ck_series_positions_computed_position_positive",
                schema: "app",
                table: "series_positions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_series_positions_finale_position",
                schema: "app",
                table: "series_positions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_series_finale_official_requires_finale",
                schema: "app",
                table: "series");

            migrationBuilder.DropColumn(
                name: "computed_position",
                schema: "app",
                table: "series_positions");

            migrationBuilder.DropColumn(
                name: "finale_position",
                schema: "app",
                table: "series_positions");

            migrationBuilder.DropColumn(
                name: "finale_official_at_utc",
                schema: "app",
                table: "series");
        }
    }
}
