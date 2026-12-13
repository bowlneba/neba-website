using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Neba.Api.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddBowlerSsns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "financial");

            migrationBuilder.CreateTable(
                name: "bowler_ssns",
                schema: "financial",
                columns: table => new
                {
                    bowler_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                    ssn_encrypted = table.Column<string>(type: "text", nullable: false),
                    ssn_hash = table.Column<string>(type: "character varying(44)", maxLength: 44, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bowler_ssns", x => x.bowler_id);
                    table.CheckConstraint("ck_bowler_ssns_ssn_present", "ssn_encrypted <> '' AND char_length(ssn_hash) = 44");
                    table.ForeignKey(
                        name: "fk_bowler_ssns_bowlers_bowler_id",
                        column: x => x.bowler_id,
                        principalSchema: "app",
                        principalTable: "bowlers",
                        principalColumn: "domain_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_bowler_ssns_ssn_hash",
                schema: "financial",
                table: "bowler_ssns",
                column: "ssn_hash",
                unique: true)
                .Annotation("Npgsql:NullsDistinct", true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bowler_ssns",
                schema: "financial");
        }
    }
}
