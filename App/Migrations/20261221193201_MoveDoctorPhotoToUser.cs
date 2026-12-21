using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace App.Migrations
{
    /// <inheritdoc />
    public partial class MoveDoctorPhotoToUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Keep existing doctor photos: copy them to the user account before dropping the column.
            migrationBuilder.Sql(
                """
                UPDATE "Users" AS u SET "PhotoPath" = d."PhotoPath"
                FROM "Doctors" AS d
                WHERE d."UserId" = u."Id" AND d."PhotoPath" IS NOT NULL;
                """);

            migrationBuilder.DropColumn(
                name: "PhotoPath",
                table: "Doctors");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PhotoPath",
                table: "Doctors",
                type: "text",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE "Doctors" AS d SET "PhotoPath" = u."PhotoPath"
                FROM "Users" AS u
                WHERE d."UserId" = u."Id";
                """);
        }
    }
}
