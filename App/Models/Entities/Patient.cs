namespace App.Models.Entities;

public class Patient
{
    public int PatientId { get; set; }  // Primary key
    public string FirstName { get; set; } = string.Empty;
    public string MiddleName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;  
    public string Email { get; set; } = string.Empty;  // unique email address for the patient
    public string Address { get; set; } = string.Empty; 
    public string PhotoPath { get; set; } = string.Empty;
    public DateOnly CreatedAt { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);

    public int UserId { get; set; }   // Foreign key to the ApplicationUser
    public ApplicationUser User { get; set; } = null!;  // Navigation property
    
    public string Specialty { get; set; } = string.Empty;  // Specialty of the patient

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();  // Navigation property to appointments

    public ICollection<ClinicalVisit> ClinicalVisits { get; set; } = new List<ClinicalVisit>();  // Navigation property to clinical visits
}