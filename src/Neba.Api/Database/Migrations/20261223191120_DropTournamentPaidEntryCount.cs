using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Neba.Api.Database.Migrations;

/// <inheritdoc />
public partial class DropTournamentPaidEntryCount : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_tournaments_paid_entry_count_nonnegative",
            schema: "app",
            table: "tournaments");

        migrationBuilder.DropColumn(
            name: "paid_entry_count",
            schema: "app",
            table: "tournaments");

        migrationBuilder.DropColumn(
            name: "paid_entry_count_copied_at_utc",
            schema: "app",
            table: "tournaments");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "paid_entry_count",
            schema: "app",
            table: "tournaments",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "paid_entry_count_copied_at_utc",
            schema: "app",
            table: "tournaments",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddCheckConstraint(
            name: "ck_tournaments_paid_entry_count_nonnegative",
            schema: "app",
            table: "tournaments",
            sql: "paid_entry_count IS NULL OR paid_entry_count >= 0");
    }
}
