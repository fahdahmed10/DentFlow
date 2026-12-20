using App.Models;
using App.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Data.Configurations;

public class AppointmentConfig : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("Appointments", table =>
        {
            table.HasCheckConstraint("CK_Appointments_EndAfterStart", "\"EndAt\" > \"StartAt\"");
            table.HasCheckConstraint("CK_Appointments_Status",
                "\"Status\" IN ('Booked', 'Rescheduled', 'Completed', 'Cancelled')");
            table.HasCheckConstraint("CK_Appointments_CalendarSyncStatus",
                "\"CalendarSyncStatus\" IN ('NotSynced', 'Synced', 'Failed')");
        });
        // The no-double-booking rule (same doctor, overlapping [StartAt, EndAt), not cancelled) is checked
        // in the booking code before saving, not in the database. The index below keeps that check fast.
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

        builder.Property(a => a.CalendarSyncStatus)
               .IsRequired()
               .HasMaxLength(20)
               .HasDefaultValue(CalendarSyncStatus.NotSynced);

        builder.Property(a => a.CalendarSyncError)
               .HasMaxLength(500);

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
