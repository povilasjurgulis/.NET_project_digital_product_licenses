using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LicenseManager.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddCurrencyAndAdminActivity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "CustomerActivityVersion",
                table: "SupportTicket",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "DecisionMessage",
                table: "SupportTicket",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "CustomerActivityVersion",
                table: "Review",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.AddColumn<bool>(
                name: "HasEurPrice",
                table: "Products",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "Currency",
                table: "Orders",
                type: "TEXT",
                nullable: false,
                defaultValue: "EUR");

            migrationBuilder.AddColumn<string>(
                name: "Currency",
                table: "Coupon",
                type: "TEXT",
                nullable: false,
                defaultValue: "EUR");

            migrationBuilder.AddColumn<string>(
                name: "MinimumCurrency",
                table: "Coupon",
                type: "TEXT",
                nullable: false,
                defaultValue: "EUR");

            migrationBuilder.AddColumn<string>(
                name: "Currency",
                table: "CartStates",
                type: "TEXT",
                nullable: false,
                defaultValue: "EUR");

            migrationBuilder.CreateTable(
                name: "AdminSeenItem",
                columns: table => new
                {
                    AdminId = table.Column<string>(type: "TEXT", nullable: false),
                    Kind = table.Column<string>(type: "TEXT", nullable: false),
                    EntityId = table.Column<int>(type: "INTEGER", nullable: false),
                    Version = table.Column<long>(type: "INTEGER", nullable: false),
                    SeenAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdminSeenItem", x => new { x.AdminId, x.Kind, x.EntityId });
                    table.ForeignKey(
                        name: "FK_AdminSeenItem_AspNetUsers_AdminId",
                        column: x => x.AdminId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductPrice",
                columns: table => new
                {
                    ProductId = table.Column<int>(type: "INTEGER", nullable: false),
                    Currency = table.Column<string>(type: "TEXT", nullable: false),
                    AmountMinor = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductPrice", x => new { x.ProductId, x.Currency });
                    table.CheckConstraint("CK_ProductPrice_Currency", "Currency <> 'EUR' AND length(Currency) = 3 AND AmountMinor >= 0");
                    table.ForeignKey(
                        name: "FK_ProductPrice_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 1,
                column: "HasEurPrice",
                value: true);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 2,
                column: "HasEurPrice",
                value: true);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 3,
                column: "HasEurPrice",
                value: true);
            // Existing customer messages become unseen independently for each administrator.
            migrationBuilder.Sql("UPDATE SupportTicket SET CustomerActivityVersion=COALESCE((SELECT MAX(Id) FROM SupportMessage WHERE SupportTicketId=SupportTicket.Id AND IsAdmin=0),0);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AdminSeenItem");

            migrationBuilder.DropTable(
                name: "ProductPrice");

            migrationBuilder.DropColumn(
                name: "CustomerActivityVersion",
                table: "SupportTicket");

            migrationBuilder.DropColumn(
                name: "DecisionMessage",
                table: "SupportTicket");

            migrationBuilder.DropColumn(
                name: "CustomerActivityVersion",
                table: "Review");

            migrationBuilder.DropColumn(
                name: "HasEurPrice",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Currency",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "Currency",
                table: "Coupon");

            migrationBuilder.DropColumn(
                name: "MinimumCurrency",
                table: "Coupon");

            migrationBuilder.DropColumn(
                name: "Currency",
                table: "CartStates");
        }
    }
}
