using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Neba.Api.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddAddressVerification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "address_cannot_be_verified",
                schema: "app",
                table: "bowlers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "software_address_status",
                schema: "app",
                table: "bowlers",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "software_address_status_at_utc",
                schema: "app",
                table: "bowlers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "software_previous_address_text",
                schema: "app",
                table: "bowlers",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                schema: "app",
                table: "bowlers",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                schema: "app",
                table: "bowling_centers",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddCheckConstraint(
                name: "ck_bowlers_software_address_status_time",
                schema: "app",
                table: "bowlers",
                sql: "(software_address_status IS NULL) = (software_address_status_at_utc IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_bowlers_software_address_status_time",
                schema: "app",
                table: "bowlers");

            migrationBuilder.DropColumn(
                name: "address_cannot_be_verified",
                schema: "app",
                table: "bowlers");

            migrationBuilder.DropColumn(
                name: "software_address_status",
                schema: "app",
                table: "bowlers");

            migrationBuilder.DropColumn(
                name: "software_address_status_at_utc",
                schema: "app",
                table: "bowlers");

            migrationBuilder.DropColumn(
                name: "software_previous_address_text",
                schema: "app",
                table: "bowlers");

            migrationBuilder.DropColumn(
                name: "xmin",
                schema: "app",
                table: "bowlers");

            migrationBuilder.DropColumn(
                name: "xmin",
                schema: "app",
                table: "bowling_centers");
        }
    }
}
