using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace App.Migrations
{
    /// <inheritdoc />
    public partial class AddToothNumberCheck : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_Treatments_ToothNumber_Fdi",
                table: "Treatments",
                sql: "\"ToothNumber\" IS NULL OR (\"ToothNumber\" / 10 BETWEEN 1 AND 4 AND \"ToothNumber\" % 10 BETWEEN 1 AND 8) OR (\"ToothNumber\" / 10 BETWEEN 5 AND 8 AND \"ToothNumber\" % 10 BETWEEN 1 AND 5)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Treatments_ToothNumber_Fdi",
                table: "Treatments");
        }
    }
}
