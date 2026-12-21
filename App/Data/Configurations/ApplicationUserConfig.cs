using App.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Data.Configurations;

public class ApplicationUserConfig : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.ToTable("Users", tableBuilder =>
        {
            // A pending request can never be active: the database refuses that state.
            tableBuilder.HasCheckConstraint(
                "CK_Users_Pending_Not_Active",
                "\"IsPending\" = false OR \"IsActive\" = false");
        });
        builder.HasKey(u => u.Id);

        builder.Property(u => u.Id).HasMaxLength(450);
        builder.Property(u => u.Email).IsRequired().HasMaxLength(256);
        builder.HasIndex(u => u.Email).IsUnique();

        builder.Property(u => u.FullName).IsRequired().HasMaxLength(150);
        builder.Property(u => u.PhotoPath).HasMaxLength(500);
        builder.Property(u => u.PasswordHash).IsRequired().HasMaxLength(500);
        builder.Property(u => u.IsActive).IsRequired().HasDefaultValue(true);
        builder.Property(u => u.IsPending).IsRequired().HasDefaultValue(false);
        builder.Property(u => u.CreatedAt).IsRequired();
        builder.Property(u => u.FailedLoginCount).IsRequired().HasDefaultValue(0);

        builder.Property(u => u.RoleId).IsRequired();

        builder.HasOne(u => u.Role)
               .WithMany(r => r.Users)
               .HasForeignKey(u => u.RoleId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
