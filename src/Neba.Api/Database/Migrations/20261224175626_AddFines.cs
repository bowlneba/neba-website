using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Neba.Api.Database.Migrations;

/// <inheritdoc />
public partial class AddFines : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "fine_templates",
            schema: "app",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                domain_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                name = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: false),
                description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                default_amount = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                is_retired = table.Column<bool>(type: "boolean", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_fine_templates", x => x.id);
                table.UniqueConstraint("ak_fine_templates_domain_id", x => x.domain_id);
                table.CheckConstraint("ck_fine_templates_default_amount_positive", "default_amount > 0");
            });

        migrationBuilder.CreateTable(
            name: "bowler_fines",
            schema: "app",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                domain_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                bowler_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                fine_template_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                name = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: false),
                amount = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                given_tournament_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                given_squad_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: true),
                status = table.Column<int>(type: "integer", nullable: false),
                paid_on = table.Column<DateOnly>(type: "date", nullable: true),
                paid_tournament_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: true),
                paid_squad_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: true),
                waive_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_bowler_fines", x => x.id);
                table.UniqueConstraint("ak_bowler_fines_domain_id", x => x.domain_id);
                table.CheckConstraint("ck_bowler_fines_amount_positive", "amount > 0");
                table.CheckConstraint("ck_bowler_fines_status_known", "status IN (0, 1, 2)");
                table.CheckConstraint("ck_bowler_fines_paid_on_when_paid", "(status = 1) = (paid_on IS NOT NULL)");
                table.CheckConstraint("ck_bowler_fines_paid_place_when_paid", "paid_tournament_id IS NULL OR paid_on IS NOT NULL");
                table.CheckConstraint("ck_bowler_fines_paid_squad_has_tournament", "paid_squad_id IS NULL OR paid_tournament_id IS NOT NULL");
                table.CheckConstraint("ck_bowler_fines_reason_when_waived", "(status = 2) = (waive_reason IS NOT NULL)");
                table.ForeignKey(
                    name: "fk_bowler_fines_bowlers_bowler_id",
                    column: x => x.bowler_id,
                    principalSchema: "app",
                    principalTable: "bowlers",
                    principalColumn: "domain_id");
                table.ForeignKey(
                    name: "fk_bowler_fines_fine_templates_fine_template_id",
                    column: x => x.fine_template_id,
                    principalSchema: "app",
                    principalTable: "fine_templates",
                    principalColumn: "domain_id");
                table.ForeignKey(
                    name: "fk_bowler_fines_squads_given_squad_id",
                    column: x => x.given_squad_id,
                    principalSchema: "app",
                    principalTable: "squads",
                    principalColumn: "domain_id");
                table.ForeignKey(
                    name: "fk_bowler_fines_squads_paid_squad_id",
                    column: x => x.paid_squad_id,
                    principalSchema: "app",
                    principalTable: "squads",
                    principalColumn: "domain_id");
                table.ForeignKey(
                    name: "fk_bowler_fines_tournaments_given_tournament_id",
                    column: x => x.given_tournament_id,
                    principalSchema: "app",
                    principalTable: "tournaments",
                    principalColumn: "domain_id");
                table.ForeignKey(
                    name: "fk_bowler_fines_tournaments_paid_tournament_id",
                    column: x => x.paid_tournament_id,
                    principalSchema: "app",
                    principalTable: "tournaments",
                    principalColumn: "domain_id");
            });

        migrationBuilder.CreateIndex(
            name: "ix_bowler_fines_bowler_id",
            schema: "app",
            table: "bowler_fines",
            column: "bowler_id");

        migrationBuilder.CreateIndex(
            name: "ix_bowler_fines_fine_template_id",
            schema: "app",
            table: "bowler_fines",
            column: "fine_template_id");

        migrationBuilder.CreateIndex(
            name: "ix_bowler_fines_given_squad_id",
            schema: "app",
            table: "bowler_fines",
            column: "given_squad_id");

        migrationBuilder.CreateIndex(
            name: "ix_bowler_fines_given_tournament_id",
            schema: "app",
            table: "bowler_fines",
            column: "given_tournament_id");

        migrationBuilder.CreateIndex(
            name: "ix_bowler_fines_paid_squad_id",
            schema: "app",
            table: "bowler_fines",
            column: "paid_squad_id");

        migrationBuilder.CreateIndex(
            name: "ix_bowler_fines_paid_tournament_id",
            schema: "app",
            table: "bowler_fines",
            column: "paid_tournament_id");

        migrationBuilder.CreateIndex(
            name: "ix_bowler_fines_status",
            schema: "app",
            table: "bowler_fines",
            column: "status");

        migrationBuilder.Sql("CREATE UNIQUE INDEX ix_fine_templates_name_lower ON app.fine_templates (lower(name));");

        // The starting list. Staff change it from here on, so it is not HasData. #374 finds No-call no-show by its ID.
        migrationBuilder.InsertData(
            schema: "app",
            table: "fine_templates",
            columns: ["domain_id", "name", "description", "default_amount", "is_retired"],
            values: new object[,]
            {
                { "01MAJNHX00DQ5AA2RZK9Q060ST", "Incomplete scoresheet", "The shaded areas of the scoresheet were not all filled in.", 10m, false },
                { "01MAJNHX00GSTKNDXGQV1KTCZM", "Improper shirt", "A shirt with no name, a name tag that is not horizontal and securely attached to the back, or a white shirt on a bowler who is not a NEBA champion.", 10m, false },
                { "01MAJNHX00W0VTHPN883T4CDJJ", "No-call no-show", "Reserved a spot, did not cancel and did not come.", 10m, false },
                { "01MAJNHX00V6JYXZ1TFTA83HZD", "Conduct", "Conduct that breaks NEBA's rules.", 25m, false },
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "bowler_fines",
            schema: "app");

        migrationBuilder.DropTable(
            name: "fine_templates",
            schema: "app");
    }
}
