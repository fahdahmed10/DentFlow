
using App.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Data.Configurations;

public class TreatmentConfig : IEntityTypeConfiguration<Treatment>
{
    public void Configure(EntityTypeBuilder<Treatment> builder)
    {
        builder.ToTable("Treatments", table =>
        {
            table.HasCheckConstraint(
                "CK_Treatments_Cost_NonNegative",
                "\"Cost\" >= 0"
            );
            table.HasCheckConstraint(
                "CK_Treatments_ToothNumber_Fdi",
                "\"ToothNumber\" IS NULL " +
                "OR (\"ToothNumber\" / 10 BETWEEN 1 AND 4 AND \"ToothNumber\" % 10 BETWEEN 1 AND 8) " +
                "OR (\"ToothNumber\" / 10 BETWEEN 5 AND 8 AND \"ToothNumber\" % 10 BETWEEN 1 AND 5)"
            );
        });

        builder.HasKey(t => t.TreatmentId);

        builder.Property(t => t.Procedure)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(t => t.ToothNumber);

        builder.Property(t => t.Notes)
            .HasMaxLength(1000);

        builder.Property(t => t.Cost)
            .HasPrecision(10, 2)
            .IsRequired();

        builder.HasOne(t => t.Visit)  //every treatment belongs to one visit.
            .WithMany(v => v.Treatments) // one visit can have many treatments
            .HasForeignKey(t => t.VisitId) // identifies the foreign-key column
            .OnDelete(DeleteBehavior.Cascade); //deleting a visit also deletes its dependent treatment records.
    }
}
// A treatment has one clinical visit. That clinical visit can have many treatments.
// The relationship is connected through the VisitId foreign key
//I chose Cascade because a treatment cannot exist independently of its parent visit. This is a deliberate deletion policy;
// the application should not provide casual deletion of clinical records.
