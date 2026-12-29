using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Neba.Api.Database.Migrations;

/// <inheritdoc />
public partial class AddTournamentArtifacts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "tournament_artifacts",
            schema: "app",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                domain_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                tournament_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                squad_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: true),
                name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                category = table.Column<int>(type: "integer", nullable: false),
                audience = table.Column<int>(type: "integer", nullable: false),
                file_container = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: false),
                file_path = table.Column<string>(type: "character varying(1023)", maxLength: 1023, nullable: false),
                file_content_type = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                file_size_in_bytes = table.Column<long>(type: "bigint", nullable: false),
                added_by = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                added_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tournament_artifacts", x => x.id);
                table.UniqueConstraint("ak_tournament_artifacts_domain_id", x => x.domain_id);
                table.CheckConstraint("ck_tournament_artifacts_audience_known", "audience IN (1, 2)");
                table.CheckConstraint("ck_tournament_artifacts_category_known", "category IN (1, 2, 3)");
                table.ForeignKey(
                    name: "fk_tournament_artifacts_squads_squad_id",
                    column: x => x.squad_id,
                    principalSchema: "app",
                    principalTable: "squads",
                    principalColumn: "domain_id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "fk_tournament_artifacts_tournaments_tournament_id",
                    column: x => x.tournament_id,
                    principalSchema: "app",
                    principalTable: "tournaments",
                    principalColumn: "domain_id");
            });

        migrationBuilder.CreateIndex(
            name: "ix_tournament_artifacts_squad_id",
            schema: "app",
            table: "tournament_artifacts",
            column: "squad_id");

        migrationBuilder.CreateIndex(
            name: "ix_tournament_artifacts_tournament_id",
            schema: "app",
            table: "tournament_artifacts",
            column: "tournament_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "tournament_artifacts",
            schema: "app");
    }
}
