using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Neba.Api.Database.Migrations;

/// <inheritdoc />
public partial class AddTinMatching : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "bowler_tax_profiles",
            schema: "financial",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                bowler_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                owner = table.Column<int>(type: "integer", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                failed_before_check = table.Column<bool>(type: "boolean", nullable: false),
                pair_hash = table.Column<string>(type: "character(44)", fixedLength: true, maxLength: 44, nullable: true),
                ssn_hash = table.Column<string>(type: "character(44)", fixedLength: true, maxLength: 44, nullable: true),
                attempts_used = table.Column<short>(type: "smallint", nullable: false),
                last_attempt_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                request_id = table.Column<Guid>(type: "uuid", nullable: true),
                submission_id = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                record_id = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                last_error_code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                verified_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                verified_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                verified_by_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                verification_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_bowler_tax_profiles", x => x.id);
                table.UniqueConstraint("ak_bowler_tax_profiles_bowler_id", x => x.bowler_id);
                table.CheckConstraint("ck_bowler_tax_profiles_attempts_used_range", "attempts_used BETWEEN 0 AND 3");
                table.CheckConstraint("ck_bowler_tax_profiles_manual_reason", "status <> 4 OR verification_reason IS NOT NULL");
                table.CheckConstraint("ck_bowler_tax_profiles_pending_request", "status <> 2 OR (request_id IS NOT NULL AND pair_hash IS NOT NULL AND last_attempt_at_utc IS NOT NULL)");
                table.CheckConstraint("ck_bowler_tax_profiles_verified", "status NOT IN (3, 4) OR (owner = 2 AND verified_at_utc IS NOT NULL AND verified_by IS NOT NULL)");
                table.ForeignKey(
                    name: "fk_bowler_tax_profiles_bowlers_bowler_id",
                    column: x => x.bowler_id,
                    principalSchema: "app",
                    principalTable: "bowlers",
                    principalColumn: "domain_id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "bowler_tax_differences",
            schema: "financial",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                bowler_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                field = table.Column<int>(type: "integer", nullable: false),
                first_seen_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                alerted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_bowler_tax_differences", x => x.id);
                table.ForeignKey(
                    name: "fk_bowler_tax_differences_bowler_tax_profiles_bowler_id",
                    column: x => x.bowler_id,
                    principalSchema: "financial",
                    principalTable: "bowler_tax_profiles",
                    principalColumn: "bowler_id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "bowler_tax_history",
            schema: "financial",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                bowler_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                action = table.Column<int>(type: "integer", nullable: false),
                reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                performed_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                performed_by_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                performed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_bowler_tax_history", x => x.id);
                table.ForeignKey(
                    name: "fk_bowler_tax_history_bowler_tax_profiles_bowler_id",
                    column: x => x.bowler_id,
                    principalSchema: "financial",
                    principalTable: "bowler_tax_profiles",
                    principalColumn: "bowler_id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_bowler_tax_differences_bowler_id_field",
            schema: "financial",
            table: "bowler_tax_differences",
            columns: new[] { "bowler_id", "field" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_bowler_tax_history_bowler_id",
            schema: "financial",
            table: "bowler_tax_history",
            column: "bowler_id");

        migrationBuilder.CreateIndex(
            name: "ix_bowler_tax_profiles_request_id",
            schema: "financial",
            table: "bowler_tax_profiles",
            column: "request_id",
            unique: true)
            .Annotation("Npgsql:NullsDistinct", true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "bowler_tax_differences",
            schema: "financial");

        migrationBuilder.DropTable(
            name: "bowler_tax_history",
            schema: "financial");

        migrationBuilder.DropTable(
            name: "bowler_tax_profiles",
            schema: "financial");
    }
}
