using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Neba.Api.Database.Migrations;

/// <inheritdoc />
public partial class AddSkippedResultScholarship : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "removed_scholarship",
            schema: "app",
            table: "skipped_tournament_results",
            type: "boolean",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "removed_scholarship",
            schema: "app",
            table: "skipped_tournament_results");
    }
}
