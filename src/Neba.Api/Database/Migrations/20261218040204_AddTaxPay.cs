using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Neba.Api.Database.Migrations;

/// <inheritdoc />
public partial class AddTaxPay : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_tax_returns_amounts",
            schema: "financial",
            table: "tax_returns");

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

        migrationBuilder.AddColumn<decimal>(
            name: "pay",
            schema: "financial",
            table: "tax_returns",
            type: "numeric(9,2)",
            precision: 9,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.CreateTable(
            name: "tax_pay_amount_changes",
            schema: "financial",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                bowler_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                tax_year = table.Column<int>(type: "integer", nullable: false),
                old_amount = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: true),
                new_amount = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: true),
                entry_count = table.Column<int>(type: "integer", nullable: false),
                changed_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                changed_by_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                changed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tax_pay_amount_changes", x => x.id);
                table.CheckConstraint("ck_tax_pay_amount_changes_amount_change", "(old_amount IS NOT NULL OR new_amount IS NOT NULL) AND (old_amount IS NULL OR old_amount > 0) AND (new_amount IS NULL OR new_amount > 0)");
                table.CheckConstraint("ck_tax_pay_amount_changes_entry_count_nonnegative", "entry_count >= 0");
                table.ForeignKey(
                    name: "fk_tax_pay_amount_changes_bowlers_bowler_id",
                    column: x => x.bowler_id,
                    principalSchema: "app",
                    principalTable: "bowlers",
                    principalColumn: "domain_id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "tax_pay_amounts",
            schema: "financial",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                domain_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                bowler_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                tax_year = table.Column<int>(type: "integer", nullable: false),
                amount = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                entry_count_when_set = table.Column<int>(type: "integer", nullable: false),
                entered_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                entered_by_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                entered_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tax_pay_amounts", x => x.id);
                table.UniqueConstraint("ak_tax_pay_amounts_domain_id", x => x.domain_id);
                table.CheckConstraint("ck_tax_pay_amounts_amount_positive", "amount > 0");
                table.CheckConstraint("ck_tax_pay_amounts_entry_count_when_set_nonnegative", "entry_count_when_set >= 0");
                table.CheckConstraint("ck_tax_pay_amounts_tax_year_range", "tax_year BETWEEN 2000 AND 2100");
                table.ForeignKey(
                    name: "fk_tax_pay_amounts_bowlers_bowler_id",
                    column: x => x.bowler_id,
                    principalSchema: "app",
                    principalTable: "bowlers",
                    principalColumn: "domain_id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "tax_pay_years",
            schema: "financial",
            columns: table => new
            {
                tax_year = table.Column<int>(type: "integer", nullable: false),
                completed_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                completed_by_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                completed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tax_pay_years", x => x.tax_year);
                table.CheckConstraint("ck_tax_pay_years_tax_year_range", "tax_year BETWEEN 2000 AND 2100");
            });

        migrationBuilder.AddCheckConstraint(
            name: "ck_tournaments_paid_entry_count_nonnegative",
            schema: "app",
            table: "tournaments",
            sql: "paid_entry_count IS NULL OR paid_entry_count >= 0");

        migrationBuilder.AddCheckConstraint(
            name: "ck_tax_returns_amounts",
            schema: "financial",
            table: "tax_returns",
            sql: "total_amount > 0 AND total_amount = tournament_prize_money + series_payouts + pay");

        migrationBuilder.CreateIndex(
            name: "ix_tax_pay_amount_changes_bowler_id",
            schema: "financial",
            table: "tax_pay_amount_changes",
            column: "bowler_id");

        migrationBuilder.CreateIndex(
            name: "ix_tax_pay_amount_changes_tax_year_bowler_id_changed_at_utc",
            schema: "financial",
            table: "tax_pay_amount_changes",
            columns: new[] { "tax_year", "bowler_id", "changed_at_utc" });

        migrationBuilder.CreateIndex(
            name: "ix_tax_pay_amounts_bowler_id",
            schema: "financial",
            table: "tax_pay_amounts",
            column: "bowler_id");

        migrationBuilder.CreateIndex(
            name: "ix_tax_pay_amounts_tax_year_bowler_id",
            schema: "financial",
            table: "tax_pay_amounts",
            columns: new[] { "tax_year", "bowler_id" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "tax_pay_amount_changes",
            schema: "financial");

        migrationBuilder.DropTable(
            name: "tax_pay_amounts",
            schema: "financial");

        migrationBuilder.DropTable(
            name: "tax_pay_years",
            schema: "financial");

        migrationBuilder.DropCheckConstraint(
            name: "ck_tournaments_paid_entry_count_nonnegative",
            schema: "app",
            table: "tournaments");

        migrationBuilder.DropCheckConstraint(
            name: "ck_tax_returns_amounts",
            schema: "financial",
            table: "tax_returns");

        migrationBuilder.DropColumn(
            name: "paid_entry_count",
            schema: "app",
            table: "tournaments");

        migrationBuilder.DropColumn(
            name: "paid_entry_count_copied_at_utc",
            schema: "app",
            table: "tournaments");

        migrationBuilder.DropColumn(
            name: "pay",
            schema: "financial",
            table: "tax_returns");

        migrationBuilder.AddCheckConstraint(
            name: "ck_tax_returns_amounts",
            schema: "financial",
            table: "tax_returns",
            sql: "total_amount > 0 AND total_amount = tournament_prize_money + series_payouts");
    }
}
