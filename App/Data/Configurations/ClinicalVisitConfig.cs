using App.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Data.Configurations;

public class ClinicalVisitConfig : IEntityTypeConfiguration<ClinicalVisit>
{
    public void Configure(EntityTypeBuilder<ClinicalVisit> builder)
    {
        builder.HasKey(cv => cv.ClinicalVisitId);

        builder.Property(cv => cv.StartAt)
            .IsRequired();

        builder.Property(cv => cv.EndAt)
            .IsRequired();

        builder.Property(cv => cv.Stage)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(cv => cv.Outcomes)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(cv => cv.ClinicalNotes)
            .HasMaxLength(2000);

        builder.Property(cv => cv.VisitDate)
            .IsRequired()
            .HasDefaultValueSql("CURRENT_DATE");

        builder.HasIndex(cv => new { cv.PatientId, cv.VisitDate });
        builder.HasIndex(cv => new { cv.DoctorId, cv.VisitDate });

        builder.HasOne(cv => cv.Appointment)
            .WithOne(a => a.Visit)
            .HasForeignKey<ClinicalVisit>(cv => cv.AppointmentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(cv => cv.Doctor)
            .WithMany(d => d.ClinicalVisits)
            .HasForeignKey(cv => cv.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(cv => cv.Patient)
            .WithMany(p => p.ClinicalVisits)
            .HasForeignKey(cv => cv.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(cv => cv.Documents)
            .WithOne(d => d.ClinicalVisit)
            .HasForeignKey(d => d.ClinicalVisitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}