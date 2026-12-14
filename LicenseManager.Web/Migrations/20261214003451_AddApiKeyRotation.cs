using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LicenseManager.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddApiKeyRotation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ReplacesKeyId",
                table: "ApiKey",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RetiresAtUtc",
                table: "ApiKey",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApiKey_ReplacesKeyId",
                table: "ApiKey",
                column: "ReplacesKeyId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ApiKey_ApiKey_ReplacesKeyId",
                table: "ApiKey",
                column: "ReplacesKeyId",
                principalTable: "ApiKey",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ApiKey_ApiKey_ReplacesKeyId",
                table: "ApiKey");

            migrationBuilder.DropIndex(
                name: "IX_ApiKey_ReplacesKeyId",
                table: "ApiKey");

            migrationBuilder.DropColumn(
                name: "ReplacesKeyId",
                table: "ApiKey");

            migrationBuilder.DropColumn(
                name: "RetiresAtUtc",
                table: "ApiKey");
        }
    }
}
