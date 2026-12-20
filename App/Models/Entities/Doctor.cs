namespace App.Models.Entities;

public class Doctor
{
    public int DoctorId { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public string Specialty { get; set; } = string.Empty;
    public string LicenseNumber { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public string? ExternalCalendarId { get; set; }

    public string? PhotoPath { get; set; }
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    public ICollection<ClinicalVisit> ClinicalVisits { get; set; } = new List<ClinicalVisit>();
}
