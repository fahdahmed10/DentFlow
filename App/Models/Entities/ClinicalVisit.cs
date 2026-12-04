namespace App.Models.Entities;


public class ClinicalVisit
{
    public int ClinicalVisitId { get; set; } // Primary key

    public DateTime StartAt { get; set; } // Date of the clinical visit

    public DateTime EndAt { get; set; } // End date of the clinical visit

    public string Stage { get; set; } = string.Empty; // Stage of the clinical visit

    public string Outcomes { get; set; } = string.Empty; // Notes for the clinical visit

    public DateOnly VisitDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow); // Date of creation of the clinical visit 

    public int AppointmentId { get; set; } // Foreign key to Appointment
    public Appointment Appointment { get; set; } = null!; // Navigation property to Appointment
    public int DoctorId { get; set; } // Foreign key to Doctor
    public Doctor Doctor { get; set; } = null!; // Navigation property to Doctor

    public int PatientId { get; set; } // Foreign key to Patient
    public Patient Patient { get; set; } = null!; // Navigation property to Patient
}