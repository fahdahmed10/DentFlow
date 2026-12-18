using App.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Data.Configurations;

public class ApplicationUserConfig : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.Email).IsRequired().HasMaxLength(256);
        builder.HasIndex(u => u.Email).IsUnique();

        builder.Property(u => u.FullName).IsRequired();
        builder.Property(u => u.PasswordHash).IsRequired();
        builder.Property(u => u.CreatedAt).IsRequired();

        builder.HasMany(u => u.CreatedPatients)
               .WithOne(p => p.CreatedBy)
               .HasForeignKey(p => p.CreatedById)
               .OnDelete(DeleteBehavior.Restrict);  

        builder.HasMany(u => u.UpdatedPatients)
               .WithOne(p => p.UpdatedBy)
               .HasForeignKey(p => p.UpdatedById)
               .OnDelete(DeleteBehavior.Restrict);

    }
}
