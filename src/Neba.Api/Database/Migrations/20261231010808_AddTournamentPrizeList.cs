using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Neba.Api.Database.Migrations;

/// <inheritdoc />
public partial class AddTournamentPrizeList : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "prize_list_copy",
            schema: "app",
            table: "tournament_artifacts",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "source_fingerprint",
            schema: "app",
            table: "tournament_artifacts",
            type: "character(64)",
            fixedLength: true,
            maxLength: 64,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "tournament_prize_lists",
            schema: "financial",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                domain_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                tournament_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                high_side_cut_total = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                saved_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tournament_prize_lists", x => x.id);
                table.UniqueConstraint("ak_tournament_prize_lists_domain_id", x => x.domain_id);
                table.CheckConstraint("ck_tournament_prize_lists_high_side_cut_total", "high_side_cut_total > 0");
                table.ForeignKey(
                    name: "fk_tournament_prize_lists_tournaments_tournament_id",
                    column: x => x.tournament_id,
                    principalSchema: "app",
                    principalTable: "tournaments",
                    principalColumn: "domain_id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "tournament_side_prizes",
            schema: "financial",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                domain_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                tournament_prize_list_id = table.Column<int>(type: "integer", nullable: false),
                kind = table.Column<int>(type: "integer", nullable: false),
                ball_reason = table.Column<int>(type: "integer", nullable: true),
                bowler_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                amount = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                counts_as_earnings = table.Column<bool>(type: "boolean", nullable: false),
                is_scholarship = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tournament_side_prizes", x => x.id);
                table.UniqueConstraint("ak_tournament_side_prizes_domain_id", x => x.domain_id);
                table.CheckConstraint("ck_tournament_side_prizes_amount_for_cash", "CASE WHEN kind = 3 THEN amount IS NULL ELSE amount IS NOT NULL AND amount > 0 END");
                table.CheckConstraint("ck_tournament_side_prizes_ball_reason_for_ball", "(kind = 3) = (ball_reason IS NOT NULL)");
                table.CheckConstraint("ck_tournament_side_prizes_ball_reason_known", "ball_reason IN (1, 2, 3)");
                table.CheckConstraint("ck_tournament_side_prizes_counts_as_earnings", "(kind NOT IN (2, 5) OR counts_as_earnings) AND (kind NOT IN (1, 3) OR NOT counts_as_earnings)");
                table.CheckConstraint("ck_tournament_side_prizes_kind_known", "kind IN (1, 2, 3, 4, 5)");
                table.CheckConstraint("ck_tournament_side_prizes_scholarship_only_when_counted", "NOT is_scholarship OR counts_as_earnings");
                table.ForeignKey(
                    name: "fk_tournament_side_prizes_bowlers_bowler_id",
                    column: x => x.bowler_id,
                    principalSchema: "app",
                    principalTable: "bowlers",
                    principalColumn: "domain_id");
                table.ForeignKey(
                    name: "fk_tournament_side_prizes_tournament_prize_lists_tournament_pr",
                    column: x => x.tournament_prize_list_id,
                    principalSchema: "financial",
                    principalTable: "tournament_prize_lists",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_tournament_artifacts_tournament_id_prize_list_copy",
            schema: "app",
            table: "tournament_artifacts",
            columns: new[] { "tournament_id", "prize_list_copy" },
            unique: true,
            filter: "prize_list_copy IS NOT NULL");

        migrationBuilder.AddCheckConstraint(
            name: "ck_tournament_artifacts_one_generated_kind",
            schema: "app",
            table: "tournament_artifacts",
            sql: "report IS NULL OR prize_list_copy IS NULL");

        migrationBuilder.AddCheckConstraint(
            name: "ck_tournament_artifacts_prize_list_copy_known",
            schema: "app",
            table: "tournament_artifacts",
            sql: "prize_list_copy IN (1, 2)");

        migrationBuilder.AddCheckConstraint(
            name: "ck_tournament_artifacts_usbc_copy_staff_only",
            schema: "app",
            table: "tournament_artifacts",
            sql: "prize_list_copy IS DISTINCT FROM 2 OR audience = 2");

        migrationBuilder.CreateIndex(
            name: "ix_tournament_prize_lists_tournament_id",
            schema: "financial",
            table: "tournament_prize_lists",
            column: "tournament_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_tournament_side_prizes_bowler_id",
            schema: "financial",
            table: "tournament_side_prizes",
            column: "bowler_id");

        migrationBuilder.CreateIndex(
            name: "ix_tournament_side_prizes_list_bowler_ball_reason",
            schema: "financial",
            table: "tournament_side_prizes",
            columns: new[] { "tournament_prize_list_id", "bowler_id", "ball_reason" },
            unique: true,
            filter: "ball_reason IN (1, 2)");

        migrationBuilder.CreateIndex(
            name: "ix_tournament_side_prizes_list_bowler_cash_kind",
            schema: "financial",
            table: "tournament_side_prizes",
            columns: new[] { "tournament_prize_list_id", "bowler_id", "kind" },
            unique: true,
            filter: "kind IN (1, 2, 4, 5)");

        migrationBuilder.CreateIndex(
            name: "ix_tournament_side_prizes_tournament_prize_list_id",
            schema: "financial",
            table: "tournament_side_prizes",
            column: "tournament_prize_list_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "tournament_side_prizes",
            schema: "financial");

        migrationBuilder.DropTable(
            name: "tournament_prize_lists",
            schema: "financial");

        migrationBuilder.DropIndex(
            name: "ix_tournament_artifacts_tournament_id_prize_list_copy",
            schema: "app",
            table: "tournament_artifacts");

        migrationBuilder.DropCheckConstraint(
            name: "ck_tournament_artifacts_one_generated_kind",
            schema: "app",
            table: "tournament_artifacts");

        migrationBuilder.DropCheckConstraint(
            name: "ck_tournament_artifacts_prize_list_copy_known",
            schema: "app",
            table: "tournament_artifacts");

        migrationBuilder.DropCheckConstraint(
            name: "ck_tournament_artifacts_usbc_copy_staff_only",
            schema: "app",
            table: "tournament_artifacts");

        migrationBuilder.DropColumn(
            name: "prize_list_copy",
            schema: "app",
            table: "tournament_artifacts");

        migrationBuilder.DropColumn(
            name: "source_fingerprint",
            schema: "app",
            table: "tournament_artifacts");
    }
}
