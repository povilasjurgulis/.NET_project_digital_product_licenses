using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LicenseManager.Web.Migrations
{
    /// <inheritdoc />
    public partial class BackfillProductMediaRevisions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // SQLite trim() without a character set removes only ASCII spaces.
            // Match all .NET whitespace characters used by Required validation.
            migrationBuilder.Sql("""
                UPDATE "Products"
                SET "MediaRevision" = lower(hex(randomblob(16)))
                WHERE "MediaRevision" IS NULL
                   OR trim("MediaRevision", char(9,10,11,12,13,32,133,160,5760,
                       8192,8193,8194,8195,8196,8197,8198,8199,8200,8201,8202,
                       8232,8233,8239,8287,12288)) = '';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Data repair is irreversible: never restore invalid/stale revision tokens.
        }
    }
}
