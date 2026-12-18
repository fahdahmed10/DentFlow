namespace App.Models.Entities;

public class DepartmentDocument
{
    public int DocumentId { get; set; }

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int? VisitId { get; set; }
    public ClinicalVisit? Visit { get; set; }

    public string UploadedById { get; set; } = string.Empty;
    public ApplicationUser UploadedBy { get; set; } = null!;

    public string DocumentType { get; set; } = string.Empty; // XRay, Scan, Report, Referral
    public string OriginalFileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;

    public DateTime UploadedAt { get; set; }
}
