namespace App.Models.Entities;

// A staff member who can sign in. Stored in the "Users" table.
public class ApplicationUser
{
    public string Id { get; set; } = Guid.NewGuid().ToString(); // text primary key (kept from the old Identity rows)
    public string Email { get; set; } = string.Empty;            // stored in lower case, unique, used to sign in
    public string FullName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;     // never the password itself, see Services/PasswordHasher.cs
    public bool IsActive { get; set; } = true;                   // inactive users cannot sign in
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Brute-force protection: after too many wrong passwords the account is locked for a few minutes.
    public int FailedLoginCount { get; set; }
    public DateTimeOffset? LockoutEnd { get; set; }

    public ICollection<Patient> CreatedPatients { get; set; } = new List<Patient>();

    public ICollection<Patient> UpdatedPatients { get; set; } = new List<Patient>();

}
