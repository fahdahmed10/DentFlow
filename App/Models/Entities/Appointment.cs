namespace App.Models.Entities;

public class Appointment
{
    public int AppointmentId { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public string Status { get; set; } = string.Empty; //Booked, Rescheduled, Completed, Cancelled
    public string? Reason { get; set; }
    public string? Notes { get; set; }
    public string? ExternalCalendarEventId { get; set; }

    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public ClinicalVisit? Visit { get; set; }
}