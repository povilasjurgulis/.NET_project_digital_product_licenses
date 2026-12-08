using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LicenseManager.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddDemoAndBundles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BundleCartItemId",
                table: "OrderItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BundleIdSnapshot",
                table: "OrderItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BundleNameSnapshot",
                table: "OrderItems",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "BundleTotalMinorSnapshot",
                table: "OrderItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "DemoSeedRun",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DemoSeedRun", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProductBundle",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    IsArchived = table.Column<bool>(type: "INTEGER", nullable: false),
                    Revision = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductBundle", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BundleCartItem",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ClientId = table.Column<string>(type: "TEXT", nullable: false),
                    ProductBundleId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BundleCartItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BundleCartItem_AspNetUsers_ClientId",
                        column: x => x.ClientId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BundleCartItem_ProductBundle_ProductBundleId",
                        column: x => x.ProductBundleId,
                        principalTable: "ProductBundle",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BundleComponent",
                columns: table => new
                {
                    ProductBundleId = table.Column<int>(type: "INTEGER", nullable: false),
                    ProductId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BundleComponent", x => new { x.ProductBundleId, x.ProductId });
                    table.ForeignKey(
                        name: "FK_BundleComponent_ProductBundle_ProductBundleId",
                        column: x => x.ProductBundleId,
                        principalTable: "ProductBundle",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BundleComponent_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BundlePrice",
                columns: table => new
                {
                    ProductBundleId = table.Column<int>(type: "INTEGER", nullable: false),
                    Currency = table.Column<string>(type: "TEXT", nullable: false),
                    AmountMinor = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BundlePrice", x => new { x.ProductBundleId, x.Currency });
                    table.CheckConstraint("CK_BundlePrice_Amount", "AmountMinor >= 0 AND length(Currency)=3");
                    table.ForeignKey(
                        name: "FK_BundlePrice_ProductBundle_ProductBundleId",
                        column: x => x.ProductBundleId,
                        principalTable: "ProductBundle",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BundleCartItem_ClientId_ProductBundleId",
                table: "BundleCartItem",
                columns: new[] { "ClientId", "ProductBundleId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BundleCartItem_ProductBundleId",
                table: "BundleCartItem",
                column: "ProductBundleId");

            migrationBuilder.CreateIndex(
                name: "IX_BundleComponent_ProductId",
                table: "BundleComponent",
                column: "ProductId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BundleCartItem");

            migrationBuilder.DropTable(
                name: "BundleComponent");

            migrationBuilder.DropTable(
                name: "BundlePrice");

            migrationBuilder.DropTable(
                name: "DemoSeedRun");

            migrationBuilder.DropTable(
                name: "ProductBundle");

            migrationBuilder.DropColumn(
                name: "BundleCartItemId",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "BundleIdSnapshot",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "BundleNameSnapshot",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "BundleTotalMinorSnapshot",
                table: "OrderItems");
        }
    }
}
