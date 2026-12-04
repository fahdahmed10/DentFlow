namespace App.Models.Entities;

public class ClinicalVisit
{
    public int ClinicalVisitId { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public string Stage { get; set; } = string.Empty; // Consultation, Treatment, FollowUp
    public string Outcomes { get; set; } = string.Empty;
    public string? ClinicalNotes { get; set; }
    public DateOnly VisitDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);

    public int? AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }

    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public ICollection<Document> Documents { get; set; } = new List<Document>();
}