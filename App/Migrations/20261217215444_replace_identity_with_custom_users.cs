using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace App.Migrations
{
    /// <summary>
    /// Replaces ASP.NET Core Identity's user storage with the app's own "Users" table.
    ///
    /// Hand-edited on purpose: EF scaffolded DROP TABLE for every AspNet* table. Instead, this migration
    ///  1. creates "Users",
    ///  2. copies every row of "AspNetUsers" into it (same Id, lower-cased Email, FullName, PasswordHash,
    ///     IsActive, CreatedAt, failed-login counter and lockout end). Identity's password hashes stay valid,
    ///     so existing users sign in with their current passwords,
    ///  3. leaves all AspNet* tables (users, roles, role assignments, claims, logins, tokens) untouched.
    ///     The app no longer reads them. Drop them by hand once you have checked the copy (see the PR notes).
    /// The copy fails loudly (and the whole migration rolls back) if an old user has no email or two
    /// emails differ only by case: no row is ever skipped silently.
    /// </summary>
    public partial class replace_identity_with_custom_users : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<string>(type: "text", nullable: false),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    FullName = table.Column<string>(type: "text", nullable: false),
                    PasswordHash = table.Column<string>(type: "text", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FailedLoginCount = table.Column<int>(type: "integer", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                table: "Users",
                column: "Email",
                unique: true);

            // A user without a password hash gets '' (which never verifies), exactly as before: they could not sign in.
            migrationBuilder.Sql("""
                INSERT INTO "Users" ("Id", "Email", "FullName", "PasswordHash", "IsActive", "CreatedAt", "FailedLoginCount", "LockoutEnd")
                SELECT "Id", lower("Email"), "FullName", COALESCE("PasswordHash", ''), "IsActive", "CreatedAt", "AccessFailedCount", "LockoutEnd"
                FROM "AspNetUsers";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The AspNet* tables were never dropped, so going back only removes the new table.
            // Note: password changes or new users made after this migration exist only in "Users" and are lost here.
            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
