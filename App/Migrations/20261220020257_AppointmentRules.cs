using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace App.Migrations
{
    /// <inheritdoc />
    public partial class AppointmentRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CalendarSyncError",
                table: "Appointments",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CalendarSyncStatus",
                table: "Appointments",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "NotSynced");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Appointments_CalendarSyncStatus",
                table: "Appointments",
                sql: "\"CalendarSyncStatus\" IN ('NotSynced', 'Synced', 'Failed')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Appointments_EndAfterStart",
                table: "Appointments",
                sql: "\"EndAt\" > \"StartAt\"");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Appointments_Status",
                table: "Appointments",
                sql: "\"Status\" IN ('Booked', 'Rescheduled', 'Completed', 'Cancelled')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Appointments_CalendarSyncStatus",
                table: "Appointments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Appointments_EndAfterStart",
                table: "Appointments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Appointments_Status",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "CalendarSyncError",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "CalendarSyncStatus",
                table: "Appointments");
        }
    }
}
