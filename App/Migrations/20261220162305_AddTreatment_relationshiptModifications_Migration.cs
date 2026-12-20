using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace App.Migrations
{
    /// <inheritdoc />
    public partial class AddTreatment_relationshiptModifications_Migration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ClinicalVisits_Doctors_DoctorId1",
                table: "ClinicalVisits");

            migrationBuilder.DropForeignKey(
                name: "FK_ClinicalVisits_Patients_PatientId1",
                table: "ClinicalVisits");

            migrationBuilder.DropIndex(
                name: "IX_ClinicalVisits_DoctorId1",
                table: "ClinicalVisits");

            migrationBuilder.DropIndex(
                name: "IX_ClinicalVisits_PatientId1",
                table: "ClinicalVisits");

            migrationBuilder.DropColumn(
                name: "DoctorId1",
                table: "ClinicalVisits");

            migrationBuilder.DropColumn(
                name: "PatientId1",
                table: "ClinicalVisits");

            migrationBuilder.CreateTable(
                name: "Treatments",
                columns: table => new
                {
                    TreatmentId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    VisitId = table.Column<int>(type: "integer", nullable: false),
                    Procedure = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ToothNumber = table.Column<int>(type: "integer", nullable: true),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Cost = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Treatments", x => x.TreatmentId);
                    table.CheckConstraint("CK_Treatments_Cost_NonNegative", "\"Cost\" >= 0");
                    table.ForeignKey(
                        name: "FK_Treatments_ClinicalVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicalVisits",
                        principalColumn: "VisitId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Treatments_VisitId",
                table: "Treatments",
                column: "VisitId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Treatments");

            migrationBuilder.AddColumn<int>(
                name: "DoctorId1",
                table: "ClinicalVisits",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PatientId1",
                table: "ClinicalVisits",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicalVisits_DoctorId1",
                table: "ClinicalVisits",
                column: "DoctorId1");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicalVisits_PatientId1",
                table: "ClinicalVisits",
                column: "PatientId1");

            migrationBuilder.AddForeignKey(
                name: "FK_ClinicalVisits_Doctors_DoctorId1",
                table: "ClinicalVisits",
                column: "DoctorId1",
                principalTable: "Doctors",
                principalColumn: "DoctorId");

            migrationBuilder.AddForeignKey(
                name: "FK_ClinicalVisits_Patients_PatientId1",
                table: "ClinicalVisits",
                column: "PatientId1",
                principalTable: "Patients",
                principalColumn: "PatientId");
        }
    }
}
