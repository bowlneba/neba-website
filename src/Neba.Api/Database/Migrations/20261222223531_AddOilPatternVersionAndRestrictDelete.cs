using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Neba.Api.Database.Migrations;

/// <inheritdoc />
public partial class AddOilPatternVersionAndRestrictDelete : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "fk_tournament_oil_patterns_oil_patterns_oil_pattern_id",
            schema: "app",
            table: "tournament_oil_patterns");

        migrationBuilder.AddColumn<uint>(
            name: "xmin",
            schema: "app",
            table: "oil_patterns",
            type: "xid",
            rowVersion: true,
            nullable: false,
            defaultValue: 0u);

        migrationBuilder.AddForeignKey(
            name: "fk_tournament_oil_patterns_oil_patterns_oil_pattern_id",
            schema: "app",
            table: "tournament_oil_patterns",
            column: "oil_pattern_id",
            principalSchema: "app",
            principalTable: "oil_patterns",
            principalColumn: "domain_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "fk_tournament_oil_patterns_oil_patterns_oil_pattern_id",
            schema: "app",
            table: "tournament_oil_patterns");

        migrationBuilder.DropColumn(
            name: "xmin",
            schema: "app",
            table: "oil_patterns");

        migrationBuilder.AddForeignKey(
            name: "fk_tournament_oil_patterns_oil_patterns_oil_pattern_id",
            schema: "app",
            table: "tournament_oil_patterns",
            column: "oil_pattern_id",
            principalSchema: "app",
            principalTable: "oil_patterns",
            principalColumn: "domain_id",
            onDelete: ReferentialAction.Cascade);
    }
}
