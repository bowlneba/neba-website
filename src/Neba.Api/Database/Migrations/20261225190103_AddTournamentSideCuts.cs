using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Neba.Api.Database.Migrations;

/// <inheritdoc />
public partial class AddTournamentSideCuts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "display_order",
            schema: "app",
            table: "side_cuts",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.Sql(
            """
            UPDATE app.side_cuts SET display_order = CASE name
                WHEN 'Women' THEN 1 WHEN 'Super Senior' THEN 2 WHEN 'Senior' THEN 3 ELSE display_order END;
            """);

        migrationBuilder.CreateTable(
            name: "tournament_side_cuts",
            schema: "app",
            columns: table => new
            {
                tournament_id = table.Column<int>(type: "integer", nullable: false),
                side_cut_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                priority = table.Column<int>(type: "integer", nullable: false),
                ratio = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tournament_side_cuts", x => new { x.tournament_id, x.side_cut_id });
                table.ForeignKey(
                    name: "fk_tournament_side_cuts_side_cuts_side_cut_id",
                    column: x => x.side_cut_id,
                    principalSchema: "app",
                    principalTable: "side_cuts",
                    principalColumn: "domain_id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_tournament_side_cuts_tournaments_tournament_id",
                    column: x => x.tournament_id,
                    principalSchema: "app",
                    principalTable: "tournaments",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_side_cuts_name",
            schema: "app",
            table: "side_cuts",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_tournament_side_cuts_side_cut_id",
            schema: "app",
            table: "tournament_side_cuts",
            column: "side_cut_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "tournament_side_cuts",
            schema: "app");

        migrationBuilder.DropIndex(
            name: "ix_side_cuts_name",
            schema: "app",
            table: "side_cuts");

        migrationBuilder.DropColumn(
            name: "display_order",
            schema: "app",
            table: "side_cuts");
    }
}
