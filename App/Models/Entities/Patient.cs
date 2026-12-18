namespace App.Models.Entities;

public class Patient
{
    public int PatientId { get; set; }  // Primary key
    public string FirstName { get; set; } = string.Empty;
    public string MiddleName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string PhoneNumbers { get; set; } = string.Empty;  
    public string Email { get; set; } = string.Empty;  // unique email address for the patient
    public string Address { get; set; } = string.Empty; 
    public string PhotoPath { get; set; } = string.Empty;
    public DateOnly CreatedAt { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);
    
    public string CreatedById { get; set; } = string.Empty;  // Foreign key to ApplicationUser

    public ApplicationUser CreatedBy { get; set; } = null!;  // Navigation property to ApplicationUser

    public DateOnly UpdatedAt { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);
    public string? UpdatedById { get; set; }  // Foreign key to ApplicationUser
    public ApplicationUser UpdatedBy { get; set; } = null!;  // Navigation property to ApplicationUser
}