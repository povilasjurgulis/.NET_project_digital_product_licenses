using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LicenseManager.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddCartAndMoneySnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Old decimal TEXT euros -> INTEGER cents; preserve all customer-edited seed prices.
            migrationBuilder.Sql("UPDATE Products SET Price = CAST(ROUND(CAST(Price AS NUMERIC) * 100, 0) AS INTEGER);");
            migrationBuilder.Sql("UPDATE OrderItems SET PriceAtTheTime = CAST(ROUND(CAST(PriceAtTheTime AS NUMERIC) * 100, 0) AS INTEGER);");
            migrationBuilder.DropIndex(
                name: "IX_Orders_ClientId",
                table: "Orders");

            migrationBuilder.AlterColumn<long>(
                name: "Price",
                table: "Products",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "TEXT");

            migrationBuilder.AddColumn<string>(
                name: "CheckoutKey",
                table: "Orders",
                type: "TEXT",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CouponCode",
                table: "Orders",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CouponSnapshot",
                table: "Orders",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "Discount",
                table: "Orders",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AlterColumn<long>(
                name: "PriceAtTheTime",
                table: "OrderItems",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "TEXT");

            migrationBuilder.AddColumn<int>(
                name: "CartItemId",
                table: "OrderItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CategoryId",
                table: "OrderItems",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "DownloadLimit",
                table: "OrderItems",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "PlanName",
                table: "OrderItems",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ProductName",
                table: "OrderItems",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "ValidityDays",
                table: "OrderItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CartItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ClientId = table.Column<string>(type: "TEXT", nullable: false),
                    ProductId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CartItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CartItems_AspNetUsers_ClientId",
                        column: x => x.ClientId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CartItems_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CartStates",
                columns: table => new
                {
                    ClientId = table.Column<string>(type: "TEXT", nullable: false),
                    CouponCode = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CartStates", x => x.ClientId);
                    table.ForeignKey(
                        name: "FK_CartStates_AspNetUsers_ClientId",
                        column: x => x.ClientId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });




            migrationBuilder.CreateIndex(
                name: "IX_Orders_ClientId_CheckoutKey",
                table: "Orders",
                columns: new[] { "ClientId", "CheckoutKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CartItems_ClientId_ProductId",
                table: "CartItems",
                columns: new[] { "ClientId", "ProductId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CartItems_ProductId",
                table: "CartItems",
                column: "ProductId");
            migrationBuilder.Sql("""
                UPDATE OrderItems SET
                  ProductName = (SELECT Name FROM Products WHERE Id = OrderItems.ProductId),
                  CategoryId = (SELECT CategoryId FROM Products WHERE Id = OrderItems.ProductId),
                  PlanName = COALESCE((SELECT PlanName FROM Licenses WHERE OrderItemId = OrderItems.OrderItemId),
                    (SELECT lp.Name FROM Products p JOIN LicensePlans lp ON lp.Id=p.DefaultLicensePlanId WHERE p.Id=OrderItems.ProductId)),
                  DownloadLimit = COALESCE((SELECT DownloadLimit FROM Licenses WHERE OrderItemId = OrderItems.OrderItemId),
                    (SELECT lp.DownloadLimit FROM Products p JOIN LicensePlans lp ON lp.Id=p.DefaultLicensePlanId WHERE p.Id=OrderItems.ProductId)),
                  ValidityDays = (SELECT lp.ValidityDays FROM Products p JOIN LicensePlans lp ON lp.Id=p.DefaultLicensePlanId WHERE p.Id=OrderItems.ProductId);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE Products SET Price = CAST(Price AS NUMERIC) / 100.0;");
            migrationBuilder.Sql("UPDATE OrderItems SET PriceAtTheTime = CAST(PriceAtTheTime AS NUMERIC) / 100.0;");
            migrationBuilder.DropTable(
                name: "CartItems");

            migrationBuilder.DropTable(
                name: "CartStates");

            migrationBuilder.DropIndex(
                name: "IX_Orders_ClientId_CheckoutKey",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "CheckoutKey",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "CouponCode",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "CouponSnapshot",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "Discount",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "CartItemId",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "CategoryId",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "DownloadLimit",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "PlanName",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "ProductName",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "ValidityDays",
                table: "OrderItems");

            migrationBuilder.AlterColumn<decimal>(
                name: "Price",
                table: "Products",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<decimal>(
                name: "PriceAtTheTime",
                table: "OrderItems",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER");




            migrationBuilder.CreateIndex(
                name: "IX_Orders_ClientId",
                table: "Orders",
                column: "ClientId");
        }
    }
}
