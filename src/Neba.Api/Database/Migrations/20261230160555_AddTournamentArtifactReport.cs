using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Neba.Api.Database.Migrations;

/// <inheritdoc />
public partial class AddTournamentArtifactReport : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "report",
            schema: "app",
            table: "tournament_artifacts",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "outdated_at_utc",
            schema: "app",
            table: "tournament_artifacts",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "ix_tournament_artifacts_tournament_id_report",
            schema: "app",
            table: "tournament_artifacts",
            columns: new[] { "tournament_id", "report" },
            unique: true,
            filter: "report IS NOT NULL");

        migrationBuilder.AddCheckConstraint(
            name: "ck_tournament_artifacts_report_saved",
            schema: "app",
            table: "tournament_artifacts",
            sql: "report IN (1, 2)");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_tournament_artifacts_tournament_id_report",
            schema: "app",
            table: "tournament_artifacts");

        migrationBuilder.DropCheckConstraint(
            name: "ck_tournament_artifacts_report_saved",
            schema: "app",
            table: "tournament_artifacts");

        migrationBuilder.DropColumn(
            name: "report",
            schema: "app",
            table: "tournament_artifacts");

        migrationBuilder.DropColumn(
            name: "outdated_at_utc",
            schema: "app",
            table: "tournament_artifacts");
    }
}
