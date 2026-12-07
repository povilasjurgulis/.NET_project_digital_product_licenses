using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LicenseManager.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddLicenseManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DefaultLicensePlanId",
                table: "Products",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "Origin",
                table: "Orders",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "ExpiresAtUtc",
                table: "Licenses",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlanName",
                table: "Licenses",
                type: "TEXT",
                nullable: false,
                defaultValue: "Standartinis");

            migrationBuilder.AddColumn<string>(
                name: "Revision",
                table: "Licenses",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "LicensePlans",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    NormalizedName = table.Column<string>(type: "TEXT", nullable: false),
                    DownloadLimit = table.Column<int>(type: "INTEGER", nullable: false),
                    ValidityDays = table.Column<int>(type: "INTEGER", nullable: true),
                    IsArchived = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LicensePlans", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "LicensePlans",
                columns: new[] { "Id", "DownloadLimit", "IsArchived", "Name", "NormalizedName", "ValidityDays" },
                values: new object[] { 1, 3, false, "Standartinis", "STANDARTINIS", null });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 1,
                column: "DefaultLicensePlanId",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 2,
                column: "DefaultLicensePlanId",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 3,
                column: "DefaultLicensePlanId",
                value: 1);

            migrationBuilder.CreateIndex(
                name: "IX_Products_DefaultLicensePlanId",
                table: "Products",
                column: "DefaultLicensePlanId");

            migrationBuilder.CreateIndex(
                name: "IX_LicensePlans_NormalizedName",
                table: "LicensePlans",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Products_LicensePlans_DefaultLicensePlanId",
                table: "Products",
                column: "DefaultLicensePlanId",
                principalTable: "LicensePlans",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Products_LicensePlans_DefaultLicensePlanId",
                table: "Products");

            migrationBuilder.DropTable(
                name: "LicensePlans");

            migrationBuilder.DropIndex(
                name: "IX_Products_DefaultLicensePlanId",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "DefaultLicensePlanId",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Origin",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "ExpiresAtUtc",
                table: "Licenses");

            migrationBuilder.DropColumn(
                name: "PlanName",
                table: "Licenses");

            migrationBuilder.DropColumn(
                name: "Revision",
                table: "Licenses");
        }
    }
}
