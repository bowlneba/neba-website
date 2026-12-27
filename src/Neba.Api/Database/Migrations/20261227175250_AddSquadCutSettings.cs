using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Neba.Api.Database.Migrations;

/// <inheritdoc />
public partial class AddSquadCutSettings : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<short>(
            name: "games_per_squad",
            schema: "app",
            table: "tournaments",
            type: "smallint",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "squad_cut_ratio",
            schema: "app",
            table: "tournaments",
            type: "numeric(3,1)",
            precision: 3,
            scale: 1,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "abbreviation",
            schema: "app",
            table: "side_cuts",
            type: "character varying(3)",
            maxLength: 3,
            nullable: true);

        // Filled before it is required and unique. A side cut not named here stops the migration.
        migrationBuilder.Sql("""
            UPDATE app.side_cuts
            SET abbreviation = CASE name WHEN 'Women' THEN 'W' WHEN 'Super Senior' THEN 'SS' WHEN 'Senior' THEN 'SR' END
            WHERE name IN ('Women', 'Super Senior', 'Senior');
            """);

        migrationBuilder.AlterColumn<string>(
            name: "abbreviation",
            schema: "app",
            table: "side_cuts",
            type: "character varying(3)",
            maxLength: 3,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(3)",
            oldMaxLength: 3,
            oldNullable: true);

        migrationBuilder.AddCheckConstraint(
            name: "ck_tournaments_games_per_squad",
            schema: "app",
            table: "tournaments",
            sql: "games_per_squad IS NULL OR games_per_squad >= 1");

        migrationBuilder.AddCheckConstraint(
            name: "ck_tournaments_squad_cut_ratio",
            schema: "app",
            table: "tournaments",
            sql: "squad_cut_ratio IS NULL OR squad_cut_ratio >= 1");

        migrationBuilder.CreateIndex(
            name: "ix_side_cuts_abbreviation",
            schema: "app",
            table: "side_cuts",
            column: "abbreviation",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_tournaments_games_per_squad",
            schema: "app",
            table: "tournaments");

        migrationBuilder.DropCheckConstraint(
            name: "ck_tournaments_squad_cut_ratio",
            schema: "app",
            table: "tournaments");

        migrationBuilder.DropIndex(
            name: "ix_side_cuts_abbreviation",
            schema: "app",
            table: "side_cuts");

        migrationBuilder.DropColumn(
            name: "games_per_squad",
            schema: "app",
            table: "tournaments");

        migrationBuilder.DropColumn(
            name: "squad_cut_ratio",
            schema: "app",
            table: "tournaments");

        migrationBuilder.DropColumn(
            name: "abbreviation",
            schema: "app",
            table: "side_cuts");
    }
}
