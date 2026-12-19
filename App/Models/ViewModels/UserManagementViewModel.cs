namespace App.Models.ViewModels;

public class PendingStaffRequestViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public DateTime RequestedAt { get; set; }
    public string? Specialty { get; set; }
    public string? LicenseNumber { get; set; }
}

public class UserManagementViewModel
{
    public List<PendingStaffRequestViewModel> PendingRequests { get; set; } = new();
    public List<UserListItemViewModel> Users { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalUsers { get; set; }
    public int TotalPages { get; set; }
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}
