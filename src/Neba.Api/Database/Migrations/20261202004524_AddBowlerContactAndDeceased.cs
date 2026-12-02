using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Neba.Api.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddBowlerContactAndDeceased : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "city",
                schema: "app",
                table: "bowlers",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "country",
                schema: "app",
                table: "bowlers",
                type: "character(2)",
                fixedLength: true,
                maxLength: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "email_address",
                schema: "app",
                table: "bowlers",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deceased",
                schema: "app",
                table: "bowlers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<double>(
                name: "latitude",
                schema: "app",
                table: "bowlers",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "legacy_address_text",
                schema: "app",
                table: "bowlers",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "longitude",
                schema: "app",
                table: "bowlers",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "postal_code",
                schema: "app",
                table: "bowlers",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "region",
                schema: "app",
                table: "bowlers",
                type: "character(2)",
                fixedLength: true,
                maxLength: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "street",
                schema: "app",
                table: "bowlers",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "unit",
                schema: "app",
                table: "bowlers",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "city",
                schema: "app",
                table: "bowlers");

            migrationBuilder.DropColumn(
                name: "country",
                schema: "app",
                table: "bowlers");

            migrationBuilder.DropColumn(
                name: "email_address",
                schema: "app",
                table: "bowlers");

            migrationBuilder.DropColumn(
                name: "is_deceased",
                schema: "app",
                table: "bowlers");

            migrationBuilder.DropColumn(
                name: "latitude",
                schema: "app",
                table: "bowlers");

            migrationBuilder.DropColumn(
                name: "legacy_address_text",
                schema: "app",
                table: "bowlers");

            migrationBuilder.DropColumn(
                name: "longitude",
                schema: "app",
                table: "bowlers");

            migrationBuilder.DropColumn(
                name: "postal_code",
                schema: "app",
                table: "bowlers");

            migrationBuilder.DropColumn(
                name: "region",
                schema: "app",
                table: "bowlers");

            migrationBuilder.DropColumn(
                name: "street",
                schema: "app",
                table: "bowlers");

            migrationBuilder.DropColumn(
                name: "unit",
                schema: "app",
                table: "bowlers");
        }
    }
}
