using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Neba.Api.Database.Migrations;

/// <inheritdoc />
public partial class AddMatchPlay : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "match_play_results",
            schema: "historical",
            columns: table => new
            {
                tournament_id = table.Column<int>(type: "integer", nullable: false),
                bowler_id = table.Column<int>(type: "integer", nullable: false),
                round = table.Column<short>(type: "smallint", nullable: false),
                score = table.Column<int>(type: "integer", nullable: true),
                games = table.Column<int>(type: "integer", nullable: true),
                high_game = table.Column<int>(type: "integer", nullable: true),
                won = table.Column<bool>(type: "boolean", nullable: false),
                forfeited = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_historical_match_play_results", x => new { x.tournament_id, x.bowler_id, x.round });
                table.ForeignKey(
                    name: "fk_match_play_results_bowlers_bowler_id",
                    column: x => x.bowler_id,
                    principalSchema: "app",
                    principalTable: "bowlers",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_match_play_results_tournaments_tournament_id",
                    column: x => x.tournament_id,
                    principalSchema: "app",
                    principalTable: "tournaments",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "matches",
            schema: "app",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                domain_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                tournament_id = table.Column<int>(type: "integer", nullable: false),
                bracket_side = table.Column<int>(type: "integer", nullable: true),
                round = table.Column<short>(type: "smallint", nullable: false),
                match_number = table.Column<short>(type: "smallint", nullable: false),
                advancing_count = table.Column<short>(type: "smallint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_matches", x => x.id);
                table.UniqueConstraint("ak_matches_domain_id", x => x.domain_id);
                table.CheckConstraint("ck_matches_advancing_count", "advancing_count >= 1");
                table.CheckConstraint("ck_matches_match_number", "match_number >= 1");
                table.CheckConstraint("ck_matches_round", "round >= 1");
                table.ForeignKey(
                    name: "fk_matches_tournaments_tournament_id",
                    column: x => x.tournament_id,
                    principalSchema: "app",
                    principalTable: "tournaments",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "tournament_finalists",
            schema: "app",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                domain_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                tournament_id = table.Column<int>(type: "integer", nullable: false),
                bowler_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                seed = table.Column<short>(type: "smallint", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tournament_finalists", x => x.id);
                table.UniqueConstraint("ak_tournament_finalists_domain_id", x => x.domain_id);
                table.CheckConstraint("ck_tournament_finalists_seed", "seed IS NULL OR seed >= 1");
                table.ForeignKey(
                    name: "fk_tournament_finalists_bowlers_bowler_id",
                    column: x => x.bowler_id,
                    principalSchema: "app",
                    principalTable: "bowlers",
                    principalColumn: "domain_id");
                table.ForeignKey(
                    name: "fk_tournament_finalists_tournaments_tournament_id",
                    column: x => x.tournament_id,
                    principalSchema: "app",
                    principalTable: "tournaments",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "match_competitors",
            schema: "app",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                match_id = table.Column<int>(type: "integer", nullable: false),
                finalist_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                won = table.Column<bool>(type: "boolean", nullable: false),
                forfeited = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                forfeit_reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_match_competitors", x => x.id);
                table.CheckConstraint("ck_match_competitors_not_won_and_forfeited", "NOT (won AND forfeited)");
                table.CheckConstraint("ck_match_competitors_reason_needs_forfeit", "forfeit_reason IS NULL OR forfeited");
                table.ForeignKey(
                    name: "fk_match_competitors_matches_match_id",
                    column: x => x.match_id,
                    principalSchema: "app",
                    principalTable: "matches",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_match_competitors_tournament_finalists_finalist_id",
                    column: x => x.finalist_id,
                    principalSchema: "app",
                    principalTable: "tournament_finalists",
                    principalColumn: "domain_id");
            });

        migrationBuilder.CreateTable(
            name: "match_game_scores",
            schema: "app",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                match_competitor_id = table.Column<int>(type: "integer", nullable: false),
                game_number = table.Column<short>(type: "smallint", nullable: false),
                bowler_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: true),
                score = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_match_game_scores", x => x.id);
                table.CheckConstraint("ck_match_game_scores_game_number", "game_number >= 1");
                table.CheckConstraint("ck_match_game_scores_score", "score BETWEEN 0 AND 300");
                table.ForeignKey(
                    name: "fk_match_game_scores_bowlers_bowler_id",
                    column: x => x.bowler_id,
                    principalSchema: "app",
                    principalTable: "bowlers",
                    principalColumn: "domain_id");
                table.ForeignKey(
                    name: "fk_match_game_scores_match_competitors_match_competitor_id",
                    column: x => x.match_competitor_id,
                    principalSchema: "app",
                    principalTable: "match_competitors",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_match_competitors_finalist_id",
            schema: "app",
            table: "match_competitors",
            column: "finalist_id");

        migrationBuilder.CreateIndex(
            name: "ix_match_competitors_match_id_finalist_id",
            schema: "app",
            table: "match_competitors",
            columns: new[] { "match_id", "finalist_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_match_game_scores_bowler_id",
            schema: "app",
            table: "match_game_scores",
            column: "bowler_id");

        migrationBuilder.CreateIndex(
            name: "ix_match_game_scores_match_competitor_id_game_number",
            schema: "app",
            table: "match_game_scores",
            columns: new[] { "match_competitor_id", "game_number" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_historical_match_play_results_bowler_id",
            schema: "historical",
            table: "match_play_results",
            column: "bowler_id");

        migrationBuilder.CreateIndex(
            name: "ix_matches_tournament_id_bracket_side_round_match_number",
            schema: "app",
            table: "matches",
            columns: new[] { "tournament_id", "bracket_side", "round", "match_number" },
            unique: true)
            .Annotation("Npgsql:NullsDistinct", false);

        migrationBuilder.CreateIndex(
            name: "ix_tournament_finalists_bowler_id",
            schema: "app",
            table: "tournament_finalists",
            column: "bowler_id");

        migrationBuilder.CreateIndex(
            name: "ix_tournament_finalists_tournament_id_bowler_id",
            schema: "app",
            table: "tournament_finalists",
            columns: new[] { "tournament_id", "bowler_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_tournament_finalists_tournament_id_seed",
            schema: "app",
            table: "tournament_finalists",
            columns: new[] { "tournament_id", "seed" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "match_game_scores",
            schema: "app");

        migrationBuilder.DropTable(
            name: "match_play_results",
            schema: "historical");

        migrationBuilder.DropTable(
            name: "match_competitors",
            schema: "app");

        migrationBuilder.DropTable(
            name: "matches",
            schema: "app");

        migrationBuilder.DropTable(
            name: "tournament_finalists",
            schema: "app");
    }
}
