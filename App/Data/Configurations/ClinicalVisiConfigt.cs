using App.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Data.Configurations;

public class ClinicalVisitConfig : IEntityTypeConfiguration<ClinicalVisit>
{
    public void Configure(EntityTypeBuilder<ClinicalVisit> builder)
    {
        builder.ToTable("ClinicalVisits");
        builder.HasKey(cv => cv.VisitId);

        builder.Property(cv => cv.PatientId).IsRequired();
        builder.Property(cv => cv.DoctorId).IsRequired();
        builder.Property(cv => cv.AppointmentId);

        builder.Property(cv => cv.Stage)
               .IsRequired()
               .HasMaxLength(40);

        builder.Property(cv => cv.Outcome)
               .HasMaxLength(500);

        builder.Property(cv => cv.ClinicalNotes)
               .HasMaxLength(2000);

        builder.Property(cv => cv.VisitDate).IsRequired();

        builder.HasIndex(cv => cv.PatientId);
        builder.HasIndex(cv => cv.AppointmentId).IsUnique();

        builder.HasOne(cv => cv.Patient)
       .WithMany(p => p.ClinicalVisits)
       .HasForeignKey(cv => cv.PatientId)
       .OnDelete(DeleteBehavior.Restrict);

       builder.HasOne(cv => cv.Doctor)
              .WithMany(d => d.ClinicalVisits)
              .HasForeignKey(cv => cv.DoctorId)
              .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(cv => cv.Appointment)
               .WithOne()
               .HasForeignKey<ClinicalVisit>(cv => cv.AppointmentId)
               .OnDelete(DeleteBehavior.SetNull);
    }
}
