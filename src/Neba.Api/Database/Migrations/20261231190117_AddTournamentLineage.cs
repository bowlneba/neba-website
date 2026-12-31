using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Neba.Api.Database.Migrations;

/// <inheritdoc />
public partial class AddTournamentLineage : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "tournament_lineages",
            schema: "app",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                domain_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                tournament_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                lineage_rate = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: true),
                trophy_donation = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                typed_finals_games = table.Column<int>(type: "integer", nullable: true),
                official_entries = table.Column<int>(type: "integer", nullable: true),
                official_games_per_squad = table.Column<int>(type: "integer", nullable: true),
                official_games_not_finished = table.Column<int>(type: "integer", nullable: true),
                official_qualifying_games = table.Column<int>(type: "integer", nullable: true),
                official_finals_games = table.Column<int>(type: "integer", nullable: true),
                official_total_games = table.Column<int>(type: "integer", nullable: true),
                official_rate = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: true),
                official_trophy_donation = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                official_includes_projection = table.Column<bool>(type: "boolean", nullable: true),
                official_made_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                official_artifact_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tournament_lineages", x => x.id);
                table.UniqueConstraint("ak_tournament_lineages_domain_id", x => x.domain_id);
                table.CheckConstraint("ck_tournament_lineages_lineage_rate", "lineage_rate > 0");
                table.CheckConstraint("ck_tournament_lineages_trophy_donation", "trophy_donation >= 0");
                table.CheckConstraint("ck_tournament_lineages_typed_finals_games", "typed_finals_games >= 0");
                table.ForeignKey(
                    name: "fk_tournament_lineages_tournaments_tournament_id",
                    column: x => x.tournament_id,
                    principalSchema: "app",
                    principalTable: "tournaments",
                    principalColumn: "domain_id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_tournament_lineages_tournament_id",
            schema: "app",
            table: "tournament_lineages",
            column: "tournament_id",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "tournament_lineages",
            schema: "app");
    }
}
