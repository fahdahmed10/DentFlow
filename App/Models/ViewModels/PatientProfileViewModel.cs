namespace App.Models.ViewModels;

public class PatientProfileViewModel
{
    public int PatientId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string PhoneNumbers { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string PhotoPath { get; set; } = string.Empty;
    public DateOnly CreatedAt { get; set; }

    // What the current user may do on this page (set by the controller from the role).
    public bool CanEdit { get; set; }
    public bool CanRecordVisit { get; set; }
    public bool CanSeeClinicalNotes { get; set; }

    public IReadOnlyList<ProfileVisitItem> Visits { get; set; } = [];
    public IReadOnlyList<ProfileAppointmentItem> UpcomingAppointments { get; set; } = [];
    public IReadOnlyList<ProfileAppointmentItem> PastAppointments { get; set; } = [];
}

public class ProfileVisitItem
{
    public int VisitId { get; set; }
    public DateTime VisitDate { get; set; }          // UTC from the database
    public string Stage { get; set; } = string.Empty;
    public string DoctorName { get; set; } = string.Empty;
    public bool CanSeeCost { get; set; }
    public string? Outcome { get; set; }
    public string? ClinicalNotes { get; set; }
    public List<ProfileTreatmentItem> Treatments { get; set; } = [];

    public decimal TotalCost => Treatments.Sum(t => t.Cost);
}

public class ProfileTreatmentItem
{
    public string Procedure { get; set; } = string.Empty;
    public int? ToothNumber { get; set; }
    public string? Notes { get; set; }
    public decimal Cost { get; set; }
}

public class ProfileAppointmentItem
{
    public int AppointmentId { get; set; }
    public DateTime StartAt { get; set; }            // UTC from the database
    public DateTime EndAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public string DoctorName { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public bool HasVisit { get; set; }
}