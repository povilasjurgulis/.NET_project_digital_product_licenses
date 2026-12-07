using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LicenseManager.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddControlledDownloads : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DownloadAttempts",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ClientId = table.Column<string>(type: "TEXT", nullable: false),
                    LicenseId = table.Column<int>(type: "INTEGER", nullable: true),
                    ProductReleaseId = table.Column<int>(type: "INTEGER", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    RemoteIpAddress = table.Column<string>(type: "TEXT", nullable: true),
                    Result = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DownloadAttempts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DownloadAttempts_AspNetUsers_ClientId",
                        column: x => x.ClientId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DownloadAttempts_Licenses_LicenseId",
                        column: x => x.LicenseId,
                        principalTable: "Licenses",
                        principalColumn: "LicenseId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DownloadAttempts_ProductReleases_ProductReleaseId",
                        column: x => x.ProductReleaseId,
                        principalTable: "ProductReleases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DownloadTickets",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TokenHash = table.Column<string>(type: "TEXT", nullable: false),
                    ClientId = table.Column<string>(type: "TEXT", nullable: false),
                    LicenseId = table.Column<int>(type: "INTEGER", nullable: false),
                    ProductReleaseId = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ConsumedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DownloadTickets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DownloadTickets_AspNetUsers_ClientId",
                        column: x => x.ClientId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DownloadTickets_Licenses_LicenseId",
                        column: x => x.LicenseId,
                        principalTable: "Licenses",
                        principalColumn: "LicenseId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DownloadTickets_ProductReleases_ProductReleaseId",
                        column: x => x.ProductReleaseId,
                        principalTable: "ProductReleases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DownloadAttempts_ClientId_CreatedAtUtc",
                table: "DownloadAttempts",
                columns: new[] { "ClientId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_DownloadAttempts_LicenseId",
                table: "DownloadAttempts",
                column: "LicenseId");

            migrationBuilder.CreateIndex(
                name: "IX_DownloadAttempts_ProductReleaseId",
                table: "DownloadAttempts",
                column: "ProductReleaseId");

            migrationBuilder.CreateIndex(
                name: "IX_DownloadTickets_ClientId_LicenseId_ExpiresAtUtc",
                table: "DownloadTickets",
                columns: new[] { "ClientId", "LicenseId", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_DownloadTickets_LicenseId",
                table: "DownloadTickets",
                column: "LicenseId");

            migrationBuilder.CreateIndex(
                name: "IX_DownloadTickets_ProductReleaseId",
                table: "DownloadTickets",
                column: "ProductReleaseId");

            migrationBuilder.CreateIndex(
                name: "IX_DownloadTickets_TokenHash",
                table: "DownloadTickets",
                column: "TokenHash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DownloadAttempts");

            migrationBuilder.DropTable(
                name: "DownloadTickets");
        }
    }
}
