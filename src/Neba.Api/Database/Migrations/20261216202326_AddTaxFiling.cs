using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Neba.Api.Database.Migrations;

/// <inheritdoc />
public partial class AddTaxFiling : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "tax_filings",
            schema: "financial",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                domain_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                form = table.Column<int>(type: "integer", nullable: false),
                tax_year = table.Column<int>(type: "integer", nullable: false),
                kind = table.Column<int>(type: "integer", nullable: false),
                state = table.Column<int>(type: "integer", nullable: false),
                requested_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                requested_by_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                two_factor_accepted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                requested_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                started_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                completed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                return_count = table.Column<int>(type: "integer", nullable: false),
                total_amount = table.Column<decimal>(type: "numeric(11,2)", precision: 11, scale: 2, nullable: false),
                failure_code = table.Column<int>(type: "integer", nullable: true),
                alerted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tax_filings", x => x.id);
                table.UniqueConstraint("ak_tax_filings_domain_id", x => x.domain_id);
            });

        migrationBuilder.CreateTable(
            name: "tax_returns",
            schema: "financial",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                domain_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                form = table.Column<int>(type: "integer", nullable: false),
                tax_year = table.Column<int>(type: "integer", nullable: false),
                bowler_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                status_changed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                status_checked_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                recipient_first_name = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                recipient_last_name = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                recipient_suffix = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                recipient_street = table.Column<string>(type: "character varying(46)", maxLength: 46, nullable: false),
                recipient_unit = table.Column<string>(type: "character varying(46)", maxLength: 46, nullable: true),
                recipient_city = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                recipient_region = table.Column<string>(type: "character(2)", fixedLength: true, maxLength: 2, nullable: false),
                recipient_postal_code = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                recipient_email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                tournament_prize_money = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                series_payouts = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                total_amount = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                ssn_hash = table.Column<string>(type: "character(44)", fixedLength: true, maxLength: 44, nullable: false),
                address_override_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                prepared_filing_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                filed_filing_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: true),
                discarded_filing_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: true),
                sent_outside_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                submission_id = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                record_id = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                error_code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                error_field = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                delivery_method = table.Column<int>(type: "integer", nullable: false),
                online_access_status = table.Column<int>(type: "integer", nullable: true),
                consent_status = table.Column<int>(type: "integer", nullable: true),
                consent_checked_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                mail_filing_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: true),
                mail_requested_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                mail_ordered_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                mailing_status = table.Column<int>(type: "integer", nullable: true),
                earnings_changed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                earnings_changed_alerted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                corrected_total = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: true),
                corrected_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                corrected_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                rejected_alerted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                stuck_alerted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                unknown_status_alerted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                mail_failed_alerted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                found_sent_alerted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                reset_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                reset_alerted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tax_returns", x => x.id);
                table.UniqueConstraint("ak_tax_returns_domain_id", x => x.domain_id);
                table.CheckConstraint("ck_tax_returns_amounts", "total_amount > 0 AND total_amount = tournament_prize_money + series_payouts");
                table.CheckConstraint("ck_tax_returns_filed_by", "status NOT IN (3, 4, 5, 6) OR filed_filing_id IS NOT NULL OR sent_outside_at_utc IS NOT NULL");
                table.CheckConstraint("ck_tax_returns_vendor_ids", "status NOT IN (2, 3, 4, 5, 6) OR (submission_id IS NOT NULL AND record_id IS NOT NULL)");
                table.ForeignKey(
                    name: "fk_tax_returns_bowlers_bowler_id",
                    column: x => x.bowler_id,
                    principalSchema: "app",
                    principalTable: "bowlers",
                    principalColumn: "domain_id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_tax_returns_tax_filings_discarded_filing_id",
                    column: x => x.discarded_filing_id,
                    principalSchema: "financial",
                    principalTable: "tax_filings",
                    principalColumn: "domain_id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_tax_returns_tax_filings_filed_filing_id",
                    column: x => x.filed_filing_id,
                    principalSchema: "financial",
                    principalTable: "tax_filings",
                    principalColumn: "domain_id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_tax_returns_tax_filings_mail_filing_id",
                    column: x => x.mail_filing_id,
                    principalSchema: "financial",
                    principalTable: "tax_filings",
                    principalColumn: "domain_id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_tax_returns_tax_filings_prepared_filing_id",
                    column: x => x.prepared_filing_id,
                    principalSchema: "financial",
                    principalTable: "tax_filings",
                    principalColumn: "domain_id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_tax_returns_bowler_id",
            schema: "financial",
            table: "tax_returns",
            column: "bowler_id");

        migrationBuilder.CreateIndex(
            name: "ix_tax_returns_discarded_filing_id",
            schema: "financial",
            table: "tax_returns",
            column: "discarded_filing_id");

        migrationBuilder.CreateIndex(
            name: "ix_tax_returns_filed_filing_id",
            schema: "financial",
            table: "tax_returns",
            column: "filed_filing_id");

        migrationBuilder.CreateIndex(
            name: "ix_tax_returns_form_tax_year_bowler_id",
            schema: "financial",
            table: "tax_returns",
            columns: new[] { "form", "tax_year", "bowler_id" },
            unique: true,
            filter: "status NOT IN (6, 8)");

        migrationBuilder.CreateIndex(
            name: "ix_tax_returns_form_tax_year_ssn_hash",
            schema: "financial",
            table: "tax_returns",
            columns: new[] { "form", "tax_year", "ssn_hash" },
            unique: true,
            filter: "status NOT IN (6, 8)");

        migrationBuilder.CreateIndex(
            name: "ix_tax_returns_form_tax_year_status",
            schema: "financial",
            table: "tax_returns",
            columns: new[] { "form", "tax_year", "status" });

        migrationBuilder.CreateIndex(
            name: "ix_tax_returns_mail_filing_id",
            schema: "financial",
            table: "tax_returns",
            column: "mail_filing_id");

        migrationBuilder.CreateIndex(
            name: "ix_tax_returns_prepared_filing_id",
            schema: "financial",
            table: "tax_returns",
            column: "prepared_filing_id");

        migrationBuilder.CreateIndex(
            name: "ix_tax_returns_record_id",
            schema: "financial",
            table: "tax_returns",
            column: "record_id",
            unique: true,
            filter: "record_id IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "ix_tax_returns_submission_id",
            schema: "financial",
            table: "tax_returns",
            column: "submission_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "tax_returns",
            schema: "financial");

        migrationBuilder.DropTable(
            name: "tax_filings",
            schema: "financial");
    }
}
