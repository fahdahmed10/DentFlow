namespace App.Models.Entities;

public class Doctor
{
    public int DoctorId { get; set; } // Primary key
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty; // Unique email address for the doctor
    public string Address { get; set; } = string.Empty;
    public string PhotoPath { get; set; } = string.Empty;
    public DateOnly CreatedAt { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);
    public string Specialty { get; set; } = string.Empty; // Specialty of the doctor
    public string LicenseNumber { get; set; } = string.Empty; // License number of the doctor
    public string? Summary { get; set; } // Bio / summary of the doctor
    public string? ExternalCalendarId { get; set; } // Linked external calendar ID

    public int UserId { get; set; } // Foreign key to ApplicationUser
    public ApplicationUser User { get; set; } = null!;

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>(); // Navigation property to appointments

    public ICollection<ClinicalVisit> ClinicalVisits  {get; set; } = new List<ClinicalVisit>(); // Navigation property to Visits

}