using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Neba.Api.Database.Migrations;

/// <inheritdoc />
public partial class AddRegistrations : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "registrations",
            schema: "app",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                domain_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                squad_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                bowler_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                lane_number = table.Column<short>(type: "smallint", nullable: true),
                spot_letter = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
                bowler_membership_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: true),
                legacy_id = table.Column<int>(type: "integer", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_registrations", x => x.id);
                table.UniqueConstraint("ak_registrations_domain_id", x => x.domain_id);
                table.ForeignKey(
                    name: "fk_registrations_bowler_memberships_bowler_membership_id",
                    column: x => x.bowler_membership_id,
                    principalSchema: "app",
                    principalTable: "bowler_memberships",
                    principalColumn: "domain_id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "fk_registrations_bowlers_bowler_id",
                    column: x => x.bowler_id,
                    principalSchema: "app",
                    principalTable: "bowlers",
                    principalColumn: "domain_id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_registrations_squads_squad_id",
                    column: x => x.squad_id,
                    principalSchema: "app",
                    principalTable: "squads",
                    principalColumn: "domain_id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_registrations_bowler_id",
            schema: "app",
            table: "registrations",
            column: "bowler_id");

        migrationBuilder.CreateIndex(
            name: "ix_registrations_bowler_membership_id",
            schema: "app",
            table: "registrations",
            column: "bowler_membership_id");

        migrationBuilder.CreateIndex(
            name: "ix_registrations_legacy_id",
            schema: "app",
            table: "registrations",
            column: "legacy_id",
            unique: true)
            .Annotation("Npgsql:NullsDistinct", true);

        migrationBuilder.CreateIndex(
            name: "ix_registrations_squad_id_bowler_id",
            schema: "app",
            table: "registrations",
            columns: new[] { "squad_id", "bowler_id" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "registrations",
            schema: "app");
    }
}
