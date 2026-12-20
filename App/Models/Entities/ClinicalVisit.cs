namespace App.Models.Entities;

public class ClinicalVisit
{
    public int VisitId { get; set; }

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    public int? AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }

    public string Stage { get; set; } = string.Empty; // Consultation, Treatment, FollowUp
    public string? Outcome { get; set; }
    public string? ClinicalNotes { get; set; }

    public DateTime VisitDate { get; set; }

    public ICollection<DepartmentDocument> Documents { get; set; } = new List<DepartmentDocument>();
    public ICollection<Treatment> Treatments {get; set; } = new List<Treatment>(); //this tells the EF
    //that a clinical visit can have multiple treatments, the word ICollection represents a collection of related objects

}
