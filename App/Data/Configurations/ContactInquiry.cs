using App.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Data.Configurations;

public class ContactInquiryConfig : IEntityTypeConfiguration<ContactInquiry>
{
    public void Configure(EntityTypeBuilder<ContactInquiry> builder)
    {
        builder.HasKey(ci => ci.ContactInquiryId);

        builder.Property(ci => ci.SenderFName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(ci => ci.SenderMName)
            .HasMaxLength(100);

        builder.Property(ci => ci.SenderLName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(ci => ci.PhoneNumber)
            .HasMaxLength(50);

        builder.Property(ci => ci.Email)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(ci => ci.Subject)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(ci => ci.Message)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(ci => ci.Status)
            .IsRequired()
            .HasMaxLength(20)
            .HasDefaultValue("New");

        builder.Property(ci => ci.SubmittedAt)
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(ci => new { ci.Status, ci.SubmittedAt });
    }
}