namespace App.Models.ViewModels;

/// <summary>
/// One row of the patients table. Only the columns the table shows are loaded from the database.
/// </summary>
public class PatientListItem
{
    public int PatientId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string MiddleName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string PhoneNumbers { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhotoPath { get; set; } = string.Empty;

    // "First Middle Last", skipping the middle name when it is empty.
    public string FullName =>
        string.Join(" ", new[] { FirstName, MiddleName, LastName }.Where(part => !string.IsNullOrWhiteSpace(part)));

    public bool HasPhoto => !string.IsNullOrWhiteSpace(PhotoPath);
}

/// <summary>
/// One page of patients plus what the view needs to draw the Previous / Next controls.
/// </summary>
public class PatientListViewModel
{
    public List<PatientListItem> Patients { get; set; } = new();

    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPatients { get; set; }
    public int TotalPages { get; set; }

    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}