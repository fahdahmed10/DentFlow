using App.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Data.Configurations;

public class DoctorConfig : IEntityTypeConfiguration<Doctor>
{
    public void Configure(EntityTypeBuilder<Doctor> builder)
    {
        builder.ToTable("Doctors");
        builder.HasKey(d => d.DoctorId);

        builder.Property(d => d.UserId)
               .IsRequired()
               .HasMaxLength(450);

        builder.HasIndex(d => d.UserId)
               .IsUnique();

        builder.Property(d => d.Specialty)
               .IsRequired()
               .HasMaxLength(120);

        builder.Property(d => d.LicenseNumber)
               .IsRequired()
               .HasMaxLength(60);

        builder.HasIndex(d => d.LicenseNumber)
               .IsUnique();

        builder.Property(d => d.Bio)
               .HasMaxLength(1000);

        builder.Property(d => d.ExternalCalendarId)
               .HasMaxLength(255);

        builder.HasOne(d => d.User)
               .WithOne()
               .HasForeignKey<Doctor>(d => d.UserId)
               .OnDelete(DeleteBehavior.Restrict);

     
    }
}
