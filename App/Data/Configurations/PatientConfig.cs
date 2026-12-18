using App.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Data.Configurations;

public class PatientConfig : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> builder)
    {
        builder.HasKey(p => p.PatientId);

        builder.Property(p => p.FirstName).IsRequired().HasMaxLength(100);
        builder.Property(p => p.MiddleName).HasMaxLength(100);
        builder.Property(p => p.LastName).IsRequired().HasMaxLength(100);
        builder.Property(p => p.DateOfBirth).IsRequired();
        builder.Property(p => p.Gender).IsRequired().HasMaxLength(10);
        builder.Property(p => p.PhoneNumbers).IsRequired().HasMaxLength(50);

        builder.Property(p => p.Email).IsRequired().HasMaxLength(100);
        builder.HasIndex(p => p.Email).IsUnique();

        builder.Property(p => p.Address).HasMaxLength(200);
        builder.Property(p => p.PhotoPath).HasMaxLength(200);
        builder.Property(p => p.CreatedAt).IsRequired();

        builder.Property(p => p.UpdatedAt).IsRequired();
        builder.Property(p => p.UpdatedById).IsRequired();
        builder.Property(p => p.CreatedById).IsRequired();

        // Configure the relationships
        builder.HasOne(p => p.CreatedBy)
               .WithMany()
               .HasForeignKey(p => p.CreatedById)
               .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.UpdatedBy)
               .WithMany()
               .HasForeignKey(p => p.UpdatedById)
               .OnDelete(DeleteBehavior.Restrict);
    }
}