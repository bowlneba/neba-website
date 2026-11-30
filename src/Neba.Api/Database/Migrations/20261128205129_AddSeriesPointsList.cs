using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Neba.Api.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddSeriesPointsList : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_series_field_entries_source_shape",
                schema: "app",
                table: "series_field_entries");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "points_list_computed_at_utc",
                schema: "app",
                table: "series",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "points_list_is_stale",
                schema: "app",
                table: "series",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "points_list_official_at_utc",
                schema: "app",
                table: "series",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "points_list_status",
                schema: "app",
                table: "series",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "points_list_tournament_id",
                schema: "app",
                table: "series",
                type: "character(26)",
                fixedLength: true,
                maxLength: 26,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "series_points_list_overrides",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    domain_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                    bowler_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    points = table.Column<int>(type: "integer", nullable: true),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    created_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    applied = table.Column<bool>(type: "boolean", nullable: false),
                    series_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_series_points_list_overrides", x => x.id);
                    table.UniqueConstraint("ak_series_points_list_overrides_domain_id", x => x.domain_id);
                    table.CheckConstraint("ck_series_points_list_overrides_points", "points IS NULL OR points > 0");
                    table.ForeignKey(
                        name: "fk_series_points_list_overrides_bowlers_bowler_id",
                        column: x => x.bowler_id,
                        principalSchema: "app",
                        principalTable: "bowlers",
                        principalColumn: "domain_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_series_points_list_overrides_series_series_id",
                        column: x => x.series_id,
                        principalSchema: "app",
                        principalTable: "series",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_series_field_entries_source_shape",
                schema: "app",
                table: "series_field_entries",
                sql: "(source_stage_id IS NOT NULL AND place IS NOT NULL AND backfill_points IS NULL) OR (source_stage_id IS NULL AND place IS NULL AND backfill_points IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "ix_series_points_list_tournament_id",
                schema: "app",
                table: "series",
                column: "points_list_tournament_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_series_points_list_status_timestamps",
                schema: "app",
                table: "series",
                sql: "(points_list_status = 0 AND points_list_computed_at_utc IS NULL AND points_list_official_at_utc IS NULL) OR (points_list_status = 1 AND points_list_computed_at_utc IS NOT NULL AND points_list_official_at_utc IS NULL) OR (points_list_status = 2 AND points_list_computed_at_utc IS NOT NULL AND points_list_official_at_utc IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "ix_series_points_list_overrides_bowler_id",
                schema: "app",
                table: "series_points_list_overrides",
                column: "bowler_id");

            migrationBuilder.CreateIndex(
                name: "ix_series_points_list_overrides_series_id_bowler_id",
                schema: "app",
                table: "series_points_list_overrides",
                columns: new[] { "series_id", "bowler_id" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_series_tournaments_points_list_tournament_id",
                schema: "app",
                table: "series",
                column: "points_list_tournament_id",
                principalSchema: "app",
                principalTable: "tournaments",
                principalColumn: "domain_id");

            // A list that already ran belonged to the last Qualifying Stage (kind 1), so it takes that Stage's state.
            migrationBuilder.Sql("""
                UPDATE app.series AS s
                SET points_list_status = stage.status,
                    points_list_computed_at_utc = stage.computed_at_utc,
                    points_list_official_at_utc = stage.official_at_utc,
                    points_list_is_stale = stage.is_stale
                FROM (
                    SELECT DISTINCT ON (series_id) series_id, status, computed_at_utc, official_at_utc, is_stale
                    FROM app.series_stages
                    WHERE kind = 1
                    ORDER BY series_id, stage_order DESC
                ) AS stage
                WHERE stage.series_id = s.id AND s.backfill_as_of IS NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_series_tournaments_points_list_tournament_id",
                schema: "app",
                table: "series");

            migrationBuilder.DropTable(
                name: "series_points_list_overrides",
                schema: "app");

            migrationBuilder.DropCheckConstraint(
                name: "ck_series_field_entries_source_shape",
                schema: "app",
                table: "series_field_entries");

            migrationBuilder.DropIndex(
                name: "ix_series_points_list_tournament_id",
                schema: "app",
                table: "series");

            migrationBuilder.DropCheckConstraint(
                name: "ck_series_points_list_status_timestamps",
                schema: "app",
                table: "series");

            migrationBuilder.DropColumn(
                name: "points_list_computed_at_utc",
                schema: "app",
                table: "series");

            migrationBuilder.DropColumn(
                name: "points_list_is_stale",
                schema: "app",
                table: "series");

            migrationBuilder.DropColumn(
                name: "points_list_official_at_utc",
                schema: "app",
                table: "series");

            migrationBuilder.DropColumn(
                name: "points_list_status",
                schema: "app",
                table: "series");

            migrationBuilder.DropColumn(
                name: "points_list_tournament_id",
                schema: "app",
                table: "series");

            // Hand-added point list entries have no place in the old shape, and their picks go with the dropped table.
            migrationBuilder.Sql(
                "DELETE FROM app.series_field_entries WHERE source_stage_id IS NULL AND via_override;");

            migrationBuilder.AddCheckConstraint(
                name: "ck_series_field_entries_source_shape",
                schema: "app",
                table: "series_field_entries",
                sql: "(source_stage_id IS NOT NULL AND place IS NOT NULL AND backfill_points IS NULL) OR (source_stage_id IS NULL AND place IS NULL AND backfill_points IS NOT NULL AND via_override = FALSE)");
        }
    }
}
