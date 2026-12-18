namespace App.Models.Entities;

public class Role
{
    public int RoleId { get; set; }
    public string Name { get; set; } = string.Empty; // Patient, Doctor, Staff, Admin
    public string Description { get; set; } = string.Empty;

    public ICollection<ApplicationUser> Users { get; set; } = new List<ApplicationUser>();
}
