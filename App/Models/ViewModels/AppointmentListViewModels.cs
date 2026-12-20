using Microsoft.AspNetCore.Mvc.Rendering;

namespace App.Models.ViewModels;

/// <summary>One appointment as shown in the list and on the details page. Times are clinic local time.</summary>
public class AppointmentSummary
{
    public int AppointmentId { get; set; }
    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string? Notes { get; set; }
    public string CalendarSyncStatus { get; set; } = string.Empty;
    public string? CalendarSyncError { get; set; }

    // What the signed-in user may do with this appointment (decided in the controller).
    public bool CanReschedule { get; set; }
    public bool CanCancel { get; set; }
    public bool CanComplete { get; set; }
    public bool CanRetrySync { get; set; }

    public string StatusBadgeClass => Status switch
    {
        AppointmentStatus.Booked => "text-bg-primary",
        AppointmentStatus.Rescheduled => "text-bg-info",
        AppointmentStatus.Completed => "text-bg-success",
        AppointmentStatus.Cancelled => "text-bg-secondary",
        _ => "text-bg-light"
    };
}

/// <summary>The appointments list with its filters and paging.</summary>
public class AppointmentListViewModel
{
    public const string WhenUpcoming = "upcoming";
    public const string WhenPast = "past";
    public const string WhenAll = "all";

    public IReadOnlyList<AppointmentSummary> Appointments { get; set; } = [];

    // Current filters (echoed back into the filter form and the paging links).
    public int? DoctorId { get; set; }
    public string? Status { get; set; }
    public string When { get; set; } = WhenUpcoming;

    public int Page { get; set; }
    public int TotalPages { get; set; }
    public int TotalAppointments { get; set; }
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;

    public IReadOnlyList<SelectListItem> DoctorOptions { get; set; } = [];

    // What to show for the signed-in user's role.
    public bool CanBook { get; set; }
    public bool ShowPatientColumn { get; set; }
    public bool ShowDoctorColumn { get; set; }
    public bool ShowDoctorFilter { get; set; }
    public bool ShowCalendarColumn { get; set; }
    public string? EmptyMessage { get; set; }
}
