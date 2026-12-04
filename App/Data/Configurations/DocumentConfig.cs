using App.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Data.Configurations;

public class DocumentConfig : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.HasKey(d => d.DocumentId);

        builder.Property(d => d.DocumentType)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(d => d.FilePath)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(d => d.Description)
            .HasMaxLength(500);

        builder.Property(d => d.UploadedAt)
            .IsRequired()
            .HasDefaultValueSql("CURRENT_DATE");

        builder.HasIndex(d => d.PatientId);
        builder.HasIndex(d => d.ClinicalVisitId);

        builder.HasOne(d => d.ClinicalVisit)
            .WithMany(cv => cv.Documents)
            .HasForeignKey(d => d.ClinicalVisitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.Patient)
            .WithMany(p => p.Documents)
            .HasForeignKey(d => d.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.UploadedByUser)
            .WithMany(u => u.Documents)
            .HasForeignKey(d => d.UploadedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}