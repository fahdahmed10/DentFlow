using App.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Data.Configurations;

public class DepartmentDocumentConfig : IEntityTypeConfiguration<DepartmentDocument>
{
    public void Configure(EntityTypeBuilder<DepartmentDocument> builder)
    {
        builder.ToTable("DepartmentDocuments");
        builder.HasKey(d => d.DocumentId);

        builder.Property(d => d.PatientId).IsRequired();
        builder.Property(d => d.VisitId);

        builder.Property(d => d.UploadedById)
               .IsRequired()
               .HasMaxLength(450);

        builder.Property(d => d.DocumentType)
               .IsRequired()
               .HasMaxLength(50);

        builder.Property(d => d.OriginalFileName)
               .IsRequired()
               .HasMaxLength(255);

        builder.Property(d => d.FilePath)
               .IsRequired()
               .HasMaxLength(500);

        builder.Property(d => d.UploadedAt).IsRequired();

        builder.HasIndex(d => d.PatientId);
        builder.HasIndex(d => d.VisitId);

        builder.HasOne(d => d.Patient)
               .WithMany(p => p.DepartmentDocuments)
               .HasForeignKey(d => d.PatientId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.UploadedBy)
               .WithMany(u => u.UploadedDocuments)
               .HasForeignKey(d => d.UploadedById)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.Visit)
               .WithMany(v => v.Documents)
               .HasForeignKey(d => d.VisitId)
               .OnDelete(DeleteBehavior.SetNull);
    }
}
