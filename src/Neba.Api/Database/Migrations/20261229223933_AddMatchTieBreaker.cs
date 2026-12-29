using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Neba.Api.Database.Migrations;

/// <inheritdoc />
public partial class AddMatchTieBreaker : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "tie_breaker_score",
            schema: "app",
            table: "match_competitors",
            type: "integer",
            nullable: true);

        migrationBuilder.AddCheckConstraint(
            name: "ck_match_competitors_tie_breaker_score",
            schema: "app",
            table: "match_competitors",
            sql: "tie_breaker_score IS NULL OR tie_breaker_score >= 0");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_match_competitors_tie_breaker_score",
            schema: "app",
            table: "match_competitors");

        migrationBuilder.DropColumn(
            name: "tie_breaker_score",
            schema: "app",
            table: "match_competitors");
    }
}
