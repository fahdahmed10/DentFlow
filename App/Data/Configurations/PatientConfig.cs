using App.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Data.Configurations;

public class PatientConfig : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> builder)
    {
        builder.ToTable("Patients");
        builder.HasKey(p => p.PatientId);

        builder.Property(p => p.FirstName).IsRequired().HasMaxLength(50);
        builder.Property(p => p.MiddleName).IsRequired().HasMaxLength(50);
        builder.Property(p => p.LastName).IsRequired().HasMaxLength(50);
        builder.Property(p => p.DateOfBirth).IsRequired();
        builder.Property(p => p.Gender).IsRequired().HasMaxLength(20);
        builder.Property(p => p.PhoneNumbers).IsRequired().HasMaxLength(100);

        builder.Property(p => p.Email).IsRequired().HasMaxLength(256);
        builder.HasIndex(p => p.Email).IsUnique();

        builder.HasIndex(p => new { p.LastName, p.FirstName });

        builder.Property(p => p.Address).IsRequired().HasMaxLength(300);
        builder.Property(p => p.PhotoPath).IsRequired().HasMaxLength(500);

        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.CreatedById).IsRequired().HasMaxLength(450);

        builder.Property(p => p.UpdatedAt).IsRequired();
        builder.Property(p => p.UpdatedById).HasMaxLength(450);

        builder.Property(p => p.UserId).HasMaxLength(450);
        builder.HasIndex(p => p.UserId).IsUnique();

        builder.HasOne(p => p.CreatedBy)
               .WithMany(u => u.CreatedPatients)
               .HasForeignKey(p => p.CreatedById)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.UpdatedBy)
               .WithMany(u => u.UpdatedPatients)
               .HasForeignKey(p => p.UpdatedById)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.User)
               .WithMany(u => u.PatientProfiles)
               .HasForeignKey(p => p.UserId)
               .OnDelete(DeleteBehavior.SetNull);
               
   
    }
}
