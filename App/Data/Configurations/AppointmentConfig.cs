using App.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Data.Configurations;

public class AppointmentConfig : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("Appointments");
        builder.HasKey(a => a.AppointmentId);

        builder.Property(a => a.PatientId).IsRequired();
        builder.Property(a => a.DoctorId).IsRequired();
        builder.Property(a => a.StartAt).IsRequired();
        builder.Property(a => a.EndAt).IsRequired();

        builder.Property(a => a.Status)
               .IsRequired()
               .HasMaxLength(30);

        builder.Property(a => a.Reason)
               .HasMaxLength(500);

        builder.Property(a => a.Notes)
               .HasMaxLength(1000);

        builder.Property(a => a.ExternalCalendarEventId)
               .HasMaxLength(255);

        builder.HasIndex(a => a.PatientId);
        builder.HasIndex(a => new { a.DoctorId, a.StartAt, a.EndAt });

        builder.HasOne(a => a.Patient)
               .WithMany(p => p.Appointments)
               .HasForeignKey(a => a.PatientId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Doctor)
               .WithMany(d => d.Appointments)
               .HasForeignKey(a => a.DoctorId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
