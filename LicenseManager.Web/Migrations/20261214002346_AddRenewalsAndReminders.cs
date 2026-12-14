using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LicenseManager.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddRenewalsAndReminders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LicensePlanIdSnapshot",
                table: "OrderItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SupersededAtUtc",
                table: "Notifications",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExpiryVersion",
                table: "Licenses",
                type: "TEXT",
                nullable: false,
                defaultValue: "legacy");

            migrationBuilder.CreateTable(
                name: "LicenseReminder",
                columns: table => new
                {
                    LicenseId = table.Column<int>(type: "INTEGER", nullable: false),
                    ExpiryVersion = table.Column<string>(type: "TEXT", nullable: false),
                    Kind = table.Column<int>(type: "INTEGER", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LicenseReminder", x => new { x.LicenseId, x.ExpiryVersion, x.Kind });
                    table.ForeignKey(
                        name: "FK_LicenseReminder_Licenses_LicenseId",
                        column: x => x.LicenseId,
                        principalTable: "Licenses",
                        principalColumn: "LicenseId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReminderRun",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    LastStartedUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastCompletedUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Outcome = table.Column<string>(type: "TEXT", nullable: false),
                    GeneratedCount = table.Column<int>(type: "INTEGER", nullable: false),
                    LastLicenseId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReminderRun", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RenewalOffer",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    LicensePlanId = table.Column<int>(type: "INTEGER", nullable: false),
                    AdditionalDays = table.Column<int>(type: "INTEGER", nullable: false),
                    AdditionalDownloads = table.Column<int>(type: "INTEGER", nullable: false),
                    IsArchived = table.Column<bool>(type: "INTEGER", nullable: false),
                    Revision = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RenewalOffer", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RenewalOffer_LicensePlans_LicensePlanId",
                        column: x => x.LicensePlanId,
                        principalTable: "LicensePlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RenewalPurchase",
                columns: table => new
                {
                    OrderId = table.Column<int>(type: "INTEGER", nullable: false),
                    LicenseId = table.Column<int>(type: "INTEGER", nullable: false),
                    OfferId = table.Column<int>(type: "INTEGER", nullable: false),
                    OfferName = table.Column<string>(type: "TEXT", nullable: false),
                    OfferRevision = table.Column<string>(type: "TEXT", nullable: false),
                    ProductName = table.Column<string>(type: "TEXT", nullable: false),
                    AdditionalDays = table.Column<int>(type: "INTEGER", nullable: false),
                    AdditionalDownloads = table.Column<int>(type: "INTEGER", nullable: false),
                    AmountMinor = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RenewalPurchase", x => x.OrderId);
                    table.ForeignKey(
                        name: "FK_RenewalPurchase_Licenses_LicenseId",
                        column: x => x.LicenseId,
                        principalTable: "Licenses",
                        principalColumn: "LicenseId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RenewalPurchase_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "OrderId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RenewalPrice",
                columns: table => new
                {
                    RenewalOfferId = table.Column<int>(type: "INTEGER", nullable: false),
                    Currency = table.Column<string>(type: "TEXT", nullable: false),
                    AmountMinor = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RenewalPrice", x => new { x.RenewalOfferId, x.Currency });
                    table.CheckConstraint("CK_RenewalPrice_Amount", "AmountMinor >= 0 AND length(Currency)=3");
                    table.ForeignKey(
                        name: "FK_RenewalPrice_RenewalOffer_RenewalOfferId",
                        column: x => x.RenewalOfferId,
                        principalTable: "RenewalOffer",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RenewalHistory",
                columns: table => new
                {
                    OrderId = table.Column<int>(type: "INTEGER", nullable: false),
                    LicenseId = table.Column<int>(type: "INTEGER", nullable: false),
                    AppliedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    PreviousExpiryUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ResultingExpiryUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    PreviousLimit = table.Column<int>(type: "INTEGER", nullable: false),
                    ResultingLimit = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RenewalHistory", x => x.OrderId);
                    table.ForeignKey(
                        name: "FK_RenewalHistory_RenewalPurchase_OrderId",
                        column: x => x.OrderId,
                        principalTable: "RenewalPurchase",
                        principalColumn: "OrderId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RenewalOffer_LicensePlanId",
                table: "RenewalOffer",
                column: "LicensePlanId");

            migrationBuilder.CreateIndex(
                name: "IX_RenewalPurchase_LicenseId",
                table: "RenewalPurchase",
                column: "LicenseId");
            // Match historical plan names only; never guess from a product's later edited plan.
            migrationBuilder.Sql("UPDATE OrderItems SET LicensePlanIdSnapshot = (SELECT Id FROM LicensePlans p WHERE p.Name = OrderItems.PlanName COLLATE NOCASE LIMIT 1) WHERE LicensePlanIdSnapshot IS NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LicenseReminder");

            migrationBuilder.DropTable(
                name: "ReminderRun");

            migrationBuilder.DropTable(
                name: "RenewalHistory");

            migrationBuilder.DropTable(
                name: "RenewalPrice");

            migrationBuilder.DropTable(
                name: "RenewalPurchase");

            migrationBuilder.DropTable(
                name: "RenewalOffer");

            migrationBuilder.DropColumn(
                name: "LicensePlanIdSnapshot",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "SupersededAtUtc",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "ExpiryVersion",
                table: "Licenses");
        }
    }
}
