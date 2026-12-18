using App.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Data.Configurations;

public class RoleConfig : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Roles");
        builder.HasKey(r => r.RoleId);

        builder.Property(r => r.Name)
               .IsRequired()
               .HasMaxLength(50);

        builder.HasIndex(r => r.Name)
               .IsUnique();

        builder.Property(r => r.Description)
               .HasMaxLength(200);

        builder.HasMany(r => r.Users)
               .WithOne(u => u.Role)
               .HasForeignKey(u => u.RoleId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasData(
            new Role
            {
                RoleId = 1,
                Name = "Admin",
                Description = "Full clinic system access, user and role management, and configuration oversight"
            },
            new Role
            {
                RoleId = 2,
                Name = "Doctor",
                Description = "Clinical care access for managing appointments, clinical visits, and patient records"
            },
            new Role
            {
                RoleId = 3,
                Name = "Receptionist",
                Description = "Front-desk operations including patient registration, scheduling, and contact inquiries"
            },
            new Role
            {
                RoleId = 4,
                Name = "Patient",
                Description = "Patient portal access to view personal profile, appointments, and documents"
            }
        );
    }
}
