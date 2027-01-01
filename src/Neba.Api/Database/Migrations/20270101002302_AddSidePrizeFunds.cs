using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Neba.Api.Database.Migrations;

/// <inheritdoc />
public partial class AddSidePrizeFunds : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "side_prize_funds",
            schema: "financial",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                domain_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                tournament_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                minimum_age = table.Column<int>(type: "integer", nullable: true),
                maximum_age = table.Column<int>(type: "integer", nullable: true),
                gender = table.Column<string>(type: "character varying(1)", maxLength: 1, nullable: true),
                neba_money = table.Column<decimal>(type: "numeric(7,2)", precision: 7, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_side_prize_funds", x => x.id);
                table.UniqueConstraint("ak_side_prize_funds_domain_id", x => x.domain_id);
                table.CheckConstraint("ck_side_prize_funds_ages", "minimum_age > 0 AND maximum_age > 0 AND minimum_age <= maximum_age");
                table.CheckConstraint("ck_side_prize_funds_has_rule", "minimum_age IS NOT NULL OR maximum_age IS NOT NULL OR gender IS NOT NULL");
                table.CheckConstraint("ck_side_prize_funds_neba_money", "neba_money >= 0");
                table.ForeignKey(
                    name: "fk_side_prize_funds_tournaments_tournament_id",
                    column: x => x.tournament_id,
                    principalSchema: "app",
                    principalTable: "tournaments",
                    principalColumn: "domain_id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "side_prize_fund_contributions",
            schema: "financial",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                domain_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                side_prize_fund_id = table.Column<int>(type: "integer", nullable: false),
                sponsor_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                amount = table.Column<decimal>(type: "numeric(7,2)", precision: 7, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_side_prize_fund_contributions", x => x.id);
                table.UniqueConstraint("ak_side_prize_fund_contributions_domain_id", x => x.domain_id);
                table.CheckConstraint("ck_side_prize_fund_contributions_amount", "amount > 0");
                table.ForeignKey(
                    name: "fk_side_prize_fund_contributions_side_prize_funds_side_prize_f",
                    column: x => x.side_prize_fund_id,
                    principalSchema: "financial",
                    principalTable: "side_prize_funds",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_side_prize_fund_contributions_sponsors_sponsor_id",
                    column: x => x.sponsor_id,
                    principalSchema: "app",
                    principalTable: "sponsors",
                    principalColumn: "domain_id");
            });

        migrationBuilder.CreateTable(
            name: "side_prize_fund_places",
            schema: "financial",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                domain_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                side_prize_fund_id = table.Column<int>(type: "integer", nullable: false),
                place = table.Column<int>(type: "integer", nullable: false),
                amount = table.Column<decimal>(type: "numeric(7,2)", precision: 7, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_side_prize_fund_places", x => x.id);
                table.UniqueConstraint("ak_side_prize_fund_places_domain_id", x => x.domain_id);
                table.CheckConstraint("ck_side_prize_fund_places_amount", "amount > 0");
                table.CheckConstraint("ck_side_prize_fund_places_place", "place >= 1");
                table.ForeignKey(
                    name: "fk_side_prize_fund_places_side_prize_funds_side_prize_fund_id",
                    column: x => x.side_prize_fund_id,
                    principalSchema: "financial",
                    principalTable: "side_prize_funds",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "side_prize_fund_winners",
            schema: "financial",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                domain_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                side_prize_fund_id = table.Column<int>(type: "integer", nullable: false),
                bowler_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                place = table.Column<int>(type: "integer", nullable: false),
                amount = table.Column<decimal>(type: "numeric(7,2)", precision: 7, scale: 2, nullable: false),
                is_scholarship = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_side_prize_fund_winners", x => x.id);
                table.UniqueConstraint("ak_side_prize_fund_winners_domain_id", x => x.domain_id);
                table.CheckConstraint("ck_side_prize_fund_winners_amount", "amount > 0");
                table.CheckConstraint("ck_side_prize_fund_winners_place", "place >= 1");
                table.ForeignKey(
                    name: "fk_side_prize_fund_winners_bowlers_bowler_id",
                    column: x => x.bowler_id,
                    principalSchema: "app",
                    principalTable: "bowlers",
                    principalColumn: "domain_id");
                table.ForeignKey(
                    name: "fk_side_prize_fund_winners_side_prize_funds_side_prize_fund_id",
                    column: x => x.side_prize_fund_id,
                    principalSchema: "financial",
                    principalTable: "side_prize_funds",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_side_prize_fund_contributions_side_prize_fund_id_sponsor_id",
            schema: "financial",
            table: "side_prize_fund_contributions",
            columns: new[] { "side_prize_fund_id", "sponsor_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_side_prize_fund_contributions_sponsor_id",
            schema: "financial",
            table: "side_prize_fund_contributions",
            column: "sponsor_id");

        migrationBuilder.CreateIndex(
            name: "ix_side_prize_fund_places_side_prize_fund_id_place",
            schema: "financial",
            table: "side_prize_fund_places",
            columns: new[] { "side_prize_fund_id", "place" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_side_prize_fund_winners_bowler_id",
            schema: "financial",
            table: "side_prize_fund_winners",
            column: "bowler_id");

        migrationBuilder.CreateIndex(
            name: "ix_side_prize_fund_winners_side_prize_fund_id_bowler_id",
            schema: "financial",
            table: "side_prize_fund_winners",
            columns: new[] { "side_prize_fund_id", "bowler_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_side_prize_funds_tournament_id_name",
            schema: "financial",
            table: "side_prize_funds",
            columns: new[] { "tournament_id", "name" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "side_prize_fund_contributions",
            schema: "financial");

        migrationBuilder.DropTable(
            name: "side_prize_fund_places",
            schema: "financial");

        migrationBuilder.DropTable(
            name: "side_prize_fund_winners",
            schema: "financial");

        migrationBuilder.DropTable(
            name: "side_prize_funds",
            schema: "financial");
    }
}
