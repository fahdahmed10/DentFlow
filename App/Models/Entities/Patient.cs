namespace App.Models.Entities;

public class Patient
{
    public int PatientId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string MiddleName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string PhoneNumbers { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string PhotoPath { get; set; } = string.Empty;

    public DateOnly CreatedAt { get; set; }
    public string CreatedById { get; set; } = string.Empty;
    public ApplicationUser CreatedBy { get; set; } = null!;

    public DateOnly UpdatedAt { get; set; }
    public string? UpdatedById { get; set; }
    public ApplicationUser? UpdatedBy { get; set; }

    // Optional link to patient portal account (Phase 2)
    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    public ICollection<DepartmentDocument> DepartmentDocuments { get; set; } = new List<DepartmentDocument>();

    public ICollection<ClinicalVisit> ClinicalVisits { get; set; } = new List<ClinicalVisit>();
    
}
