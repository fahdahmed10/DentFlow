namespace App.Models.Entities;

public class Appointment
{
    public int AppointmentId {get; set;}

    public DateTime StartAt {get; set;}

    public DateTime EndAt {get; set;}

    public string  Status {get; set;} = string.Empty;

    public string? Reason {get; set;}

    public string? Notes {get; set;}

    public string  ExternalCalendarEventId {get; set;} = string.Empty;

    public int DoctorId {get; set;} // Foreign key to Doctor
    public Doctor Doctor {get; set;} = null!; // Navigation property to Doctor

    public int PatientId {get; set;} // Foreign key to Patient
    public Patient Patient {get; set;} = null!; // Navigation property to Patient  

    public ClinicalVisit visit {get; set;} = null!;
}