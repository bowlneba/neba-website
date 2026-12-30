using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Neba.Api.Database.Migrations;

/// <inheritdoc />
public partial class AddTournamentFinalsSettings : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "finals_ratio",
            schema: "app",
            table: "tournaments",
            type: "numeric(3,1)",
            precision: 3,
            scale: 1,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "finals_format",
            schema: "app",
            table: "tournaments",
            type: "integer",
            nullable: true);

        migrationBuilder.AddCheckConstraint(
            name: "ck_tournaments_finals_ratio",
            schema: "app",
            table: "tournaments",
            sql: "finals_ratio IS NULL OR finals_ratio >= 1");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_tournaments_finals_ratio",
            schema: "app",
            table: "tournaments");

        migrationBuilder.DropColumn(
            name: "finals_ratio",
            schema: "app",
            table: "tournaments");

        migrationBuilder.DropColumn(
            name: "finals_format",
            schema: "app",
            table: "tournaments");
    }
}
