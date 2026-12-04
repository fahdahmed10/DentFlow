namespace App.Models.Entities;

public class Document
{
    public int DocumentId { get; set; }
    public string DocumentType  { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public DateOnly UploadedAt { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);

    public string? Description { get; set; }

    public int? ClinicalVisitId { get; set; }
    public ClinicalVisit? ClinicalVisit { get; set; }

    public int? PatientId { get; set; }
    public Patient? Patient { get; set; }

    public int? DoctorId { get; set; }
    public Doctor? Doctor { get; set; }

    public int? UploadedByUserId  { get; set; }
    public ApplicationUser? UploadedByUser { get; set; }
}