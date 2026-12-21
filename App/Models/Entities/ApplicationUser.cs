namespace App.Models.Entities;

public class ApplicationUser
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    // True while a staff account request waits for admin approval. A pending user is never active.
    public bool IsPending { get; set; }
    // Photo for staff accounts, including doctors (patients keep it on their patient record).
    public string? PhotoPath { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int FailedLoginCount { get; set; }
    public DateTimeOffset? LockoutEnd { get; set; }

    public int RoleId { get; set; }
    public Role Role { get; set; } = null!;

    public ICollection<Patient> CreatedPatients { get; set; } = new List<Patient>();
    public ICollection<Patient> UpdatedPatients { get; set; } = new List<Patient>();
    public ICollection<Patient> PatientProfiles { get; set; } = new List<Patient>();

    public ICollection<DepartmentDocument> UploadedDocuments { get; set; } = new List<DepartmentDocument>();
    public ICollection<ContactInquiry> HandledInquiries { get; set; } = new List<ContactInquiry>();
    
}
