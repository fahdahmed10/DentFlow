using App.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Data.Configurations;

public class ContactInquiryConfig : IEntityTypeConfiguration<ContactInquiry>
{
    public void Configure(EntityTypeBuilder<ContactInquiry> builder)
    {
        builder.ToTable("ContactInquiries");
        builder.HasKey(c => c.InquiryId);

        builder.Property(c => c.SenderFname)
               .IsRequired()
               .HasMaxLength(50);

        builder.Property(c => c.SenderMname)
               .HasMaxLength(50);

        builder.Property(c => c.SenderLname)
               .IsRequired()
               .HasMaxLength(50);

        builder.Property(c => c.SenderEmail)
               .IsRequired()
               .HasMaxLength(256);

        builder.Property(c => c.SenderPhone)
               .IsRequired()
               .HasMaxLength(40);

        builder.Property(c => c.Subject)
               .IsRequired()
               .HasMaxLength(200);

        builder.Property(c => c.Message)
               .IsRequired()
               .HasMaxLength(2000);

        builder.Property(c => c.Status)
               .IsRequired()
               .HasMaxLength(30);

        builder.Property(c => c.CreatedAt).IsRequired();

        builder.Property(c => c.HandledByUserId)
               .HasMaxLength(450);

        builder.HasIndex(c => c.Status);
        builder.HasIndex(c => c.CreatedAt);
        builder.HasIndex(c => c.HandledByUserId);

        builder.HasOne(c => c.HandledBy)
               .WithMany(u => u.HandledInquiries)
               .HasForeignKey(c => c.HandledByUserId)
               .OnDelete(DeleteBehavior.SetNull);
    }
}
