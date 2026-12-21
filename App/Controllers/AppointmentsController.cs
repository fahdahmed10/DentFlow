using App.Data;
using App.Models;
using App.Models.Entities;
using App.Models.ViewModels;
using App.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace App.Controllers;

// Booking, rescheduling, cancelling and completing appointments, with one-way Google Calendar sync.
// Class level = who may enter at all; action level = narrower role rule. Both must pass.
// Ownership: patients only ever see and change their own appointments, doctors see their own schedule.
[Authorize(Roles = AppointmentRoles.Viewers)]
public class AppointmentsController : Controller
{
    private const int PageSize = 15;

    private readonly ApplicationDbContext _db;
    private readonly AppointmentService _appointments;
    private readonly IPatientAccess _patientAccess;
    private readonly ILogger<AppointmentsController> _logger;

    public AppointmentsController(
        ApplicationDbContext db,
        AppointmentService appointments,
        IPatientAccess patientAccess,
        ILogger<AppointmentsController> logger)
    {
        _db = db;
        _appointments = appointments;
        _patientAccess = patientAccess;
        _logger = logger;
    }

    // ---------- List and details ----------

    // GET /Appointments?when=upcoming&doctorId=2&status=Booked&page=1
    public async Task<IActionResult> Index(int? doctorId, string? status, string? when, int page = 1)
    {
        var viewer = await GetViewerAsync();
        when = when is AppointmentListViewModel.WhenPast or AppointmentListViewModel.WhenAll
            ? when
            : AppointmentListViewModel.WhenUpcoming;
        status = status is not null && AppointmentStatus.All.Contains(status) ? status : null;

        var query = VisibleTo(viewer).AsNoTracking();

        if (viewer.IsStaff && doctorId.HasValue)
        {
            query = query.Where(a => a.DoctorId == doctorId);
        }
        if (status is not null)
        {
            query = query.Where(a => a.Status == status);
        }

        // "Upcoming" includes an appointment that is in progress right now (it has not ended yet).
        var nowUtc = DateTime.UtcNow;
        query = when switch
        {
            AppointmentListViewModel.WhenUpcoming => query.Where(a => a.EndAt >= nowUtc).OrderBy(a => a.StartAt),
            AppointmentListViewModel.WhenPast => query.Where(a => a.EndAt < nowUtc).OrderByDescending(a => a.StartAt),
            _ => query.OrderByDescending(a => a.StartAt)
        };

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var rows = await ToRows(query.Skip((page - 1) * PageSize).Take(PageSize)).ToListAsync();

        return View(new AppointmentListViewModel
        {
            Appointments = rows.Select(row => ToSummary(row, viewer)).ToList(),
            DoctorId = viewer.IsStaff ? doctorId : null,
            Status = status,
            When = when,
            Page = page,
            TotalPages = totalPages,
            TotalAppointments = total,
            DoctorOptions = viewer.IsStaff ? await DoctorOptionsAsync(doctorId) : [],
            CanBook = viewer.IsStaff || viewer.PatientId.HasValue,
            ShowPatientColumn = !viewer.IsPatient,
            ShowDoctorColumn = !viewer.IsDoctor,
            ShowDoctorFilter = viewer.IsStaff,
            ShowCalendarColumn = viewer.IsStaff && _appointments.CalendarEnabled,
            EmptyMessage = viewer switch
            {
                { IsPatient: true, PatientId: null } => "Your account is not linked to a patient record yet. Please contact the clinic.",
                { IsDoctor: true, DoctorId: null } => "Your account has no doctor profile yet. Please ask an administrator.",
                _ => null
            }
        });
    }

    // GET /Appointments/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var viewer = await GetViewerAsync();
        var row = await ToRows(VisibleTo(viewer).AsNoTracking().Where(a => a.AppointmentId == id)).SingleOrDefaultAsync();
        if (row is null)
        {
            return await NotVisibleResultAsync(id);
        }

        ViewData["CalendarEnabled"] = _appointments.CalendarEnabled;
        return View(ToSummary(row, viewer));
    }

    // ---------- Book ----------

    // GET /Appointments/Book (staff may pass ?patientId=3 to preselect the patient, e.g. from a profile page)
    [Authorize(Roles = AppointmentRoles.Bookers)]
    [HttpGet]
    public async Task<IActionResult> Book(int? patientId)
    {
        var viewer = await GetViewerAsync();
        if (!viewer.IsStaff && viewer.PatientId is null)
        {
            TempData["Error"] = "Your account is not linked to a patient record yet. Please contact the clinic.";
            return RedirectToAction(nameof(Index));
        }

        var model = new AppointmentBookViewModel { PatientId = viewer.IsStaff ? patientId : null };
        await FillBookOptionsAsync(model, viewer);
        return View(model);
    }

    // POST /Appointments/Book
    [Authorize(Roles = AppointmentRoles.Bookers)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Book(AppointmentBookViewModel model)
    {
        var viewer = await GetViewerAsync();

        // A patient always books for themselves: the patient id comes from their login, never from the form.
        int? patientId = viewer.IsStaff ? model.PatientId : viewer.PatientId;
        if (patientId is null)
        {
            if (!viewer.IsStaff)
            {
                TempData["Error"] = "Your account is not linked to a patient record yet. Please contact the clinic.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(nameof(model.PatientId), "Please choose a patient.");
        }
        else if (!await _db.Patients.AnyAsync(p => p.PatientId == patientId))
        {
            ModelState.AddModelError(nameof(model.PatientId), "This patient was not found. Please choose from the list.");
        }

        var doctor = model.DoctorId is null ? null : await FindBookableDoctorAsync(model.DoctorId.Value);
        if (model.DoctorId is not null && doctor is null)
        {
            ModelState.AddModelError(nameof(model.DoctorId), "This doctor is not available. Please choose from the list.");
        }

        if (ModelState.IsValid)
        {
            await CheckDoctorIsFreeAsync(doctor!.DoctorId, doctor.Name, model, ignoreAppointmentId: null);
            await CheckPatientIsFreeAsync(patientId!.Value, model, ignoreAppointmentId: null);
        }

        if (!ModelState.IsValid)
        {
            await FillBookOptionsAsync(model, viewer);
            return View(model);
        }

        var appointment = new Appointment
        {
            PatientId = patientId!.Value,
            DoctorId = doctor!.DoctorId,
            StartAt = ClinicTime.ToUtc(model.StartAt!.Value),
            EndAt = ClinicTime.ToUtc(model.EndAt!.Value),
            Status = AppointmentStatus.Booked,
            Reason = Clean(model.Reason),
            Notes = viewer.IsStaff ? Clean(model.Notes) : null // staff notes are not for patients to write
        };

        _db.Set<Appointment>().Add(appointment);
        if (!await TrySaveAsync("Booking the appointment"))
        {
            await FillBookOptionsAsync(model, viewer);
            return View(model);
        }

        await SyncAndReportAsync(appointment.AppointmentId,
            $"Appointment #{appointment.AppointmentId} booked with {doctor.Name} on {Describe(model.StartAt.Value, model.EndAt.Value)}.");
        return RedirectToAction(nameof(Details), new { id = appointment.AppointmentId });
    }

    // ---------- Reschedule ----------

    // GET /Appointments/Reschedule/5
    [Authorize(Roles = AppointmentRoles.Bookers)]
    [HttpGet]
    public async Task<IActionResult> Reschedule(int id)
    {
        var viewer = await GetViewerAsync();
        var appointment = await FindVisibleAsync(id, viewer);
        if (appointment is null)
        {
            return await NotVisibleResultAsync(id);
        }
        if (!MayRescheduleOrCancel(appointment, viewer, out var refusal))
        {
            TempData["Error"] = refusal;
            return RedirectToAction(nameof(Details), new { id });
        }

        var model = ToRescheduleModel(appointment);
        model.StartAt = model.CurrentStart;
        model.EndAt = model.CurrentEnd;
        return View(model);
    }

    // POST /Appointments/Reschedule/5
    [Authorize(Roles = AppointmentRoles.Bookers)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reschedule(int id, AppointmentRescheduleViewModel model)
    {
        var viewer = await GetViewerAsync();
        var appointment = await FindVisibleAsync(id, viewer);
        if (appointment is null)
        {
            return await NotVisibleResultAsync(id);
        }
        if (!MayRescheduleOrCancel(appointment, viewer, out var refusal) ||
            !AppointmentService.CanChangeStatus(appointment.Status, AppointmentStatus.Rescheduled))
        {
            TempData["Error"] = refusal ?? $"A {appointment.Status.ToLower()} appointment cannot be rescheduled.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (ModelState.IsValid)
        {
            var newStartUtc = ClinicTime.ToUtc(model.StartAt!.Value);
            var newEndUtc = ClinicTime.ToUtc(model.EndAt!.Value);
            if (newStartUtc == appointment.StartAt && newEndUtc == appointment.EndAt)
            {
                ModelState.AddModelError(nameof(model.StartAt), "This is the current time. Choose a new time to reschedule.");
            }
            else
            {
                await CheckDoctorIsFreeAsync(appointment.DoctorId, DoctorName(appointment.Doctor), model, ignoreAppointmentId: id);
                await CheckPatientIsFreeAsync(appointment.PatientId, model, ignoreAppointmentId: id);
            }
        }

        if (!ModelState.IsValid)
        {
            var display = ToRescheduleModel(appointment);
            model.AppointmentId = display.AppointmentId;
            model.PatientName = display.PatientName;
            model.DoctorName = display.DoctorName;
            model.CurrentStart = display.CurrentStart;
            model.CurrentEnd = display.CurrentEnd;
            return View(model);
        }

        appointment.StartAt = ClinicTime.ToUtc(model.StartAt!.Value);
        appointment.EndAt = ClinicTime.ToUtc(model.EndAt!.Value);
        appointment.Status = AppointmentStatus.Rescheduled;

        if (!await TrySaveAsync("Rescheduling the appointment"))
        {
            return RedirectToAction(nameof(Details), new { id });
        }

        await SyncAndReportAsync(id, $"Appointment #{id} moved to {Describe(model.StartAt.Value, model.EndAt.Value)}.");
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------- Cancel, complete, retry sync (POST only, from buttons) ----------

    // POST /Appointments/Cancel/5. The row is kept with status Cancelled (history and dashboard), never deleted.
    [Authorize(Roles = AppointmentRoles.Bookers)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? cancelReason)
    {
        var viewer = await GetViewerAsync();
        var appointment = await FindVisibleAsync(id, viewer);
        if (appointment is null)
        {
            return await NotVisibleResultAsync(id);
        }
        if (!MayRescheduleOrCancel(appointment, viewer, out var refusal) ||
            !AppointmentService.CanChangeStatus(appointment.Status, AppointmentStatus.Cancelled))
        {
            TempData["Error"] = refusal ?? $"A {appointment.Status.ToLower()} appointment cannot be cancelled.";
            return RedirectToAction(nameof(Details), new { id });
        }

        appointment.Status = AppointmentStatus.Cancelled;
        var reason = Clean(cancelReason);
        var note = $"Cancelled by {User.Identity?.Name} on {ClinicTime.Now:yyyy-MM-dd HH:mm}" + (reason is null ? "." : $": {reason}");
        appointment.Notes = Truncate(string.IsNullOrEmpty(appointment.Notes) ? note : appointment.Notes + "\n" + note, 1000);

        if (!await TrySaveAsync("Cancelling the appointment"))
        {
            return RedirectToAction(nameof(Details), new { id });
        }

        await SyncAndReportAsync(id, $"Appointment #{id} was cancelled.");
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST /Appointments/Complete/5. Only after the appointment has started.
    [Authorize(Roles = AppointmentRoles.Completers)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id)
    {
        var viewer = await GetViewerAsync();
        var appointment = await FindVisibleAsync(id, viewer);
        if (appointment is null)
        {
            return await NotVisibleResultAsync(id);
        }
        if (!AppointmentService.CanChangeStatus(appointment.Status, AppointmentStatus.Completed))
        {
            TempData["Error"] = $"A {appointment.Status.ToLower()} appointment cannot be marked as completed.";
            return RedirectToAction(nameof(Details), new { id });
        }
        if (ClinicTime.ToLocal(appointment.StartAt) > ClinicTime.Now)
        {
            TempData["Error"] = "An appointment can only be marked as completed after it has started.";
            return RedirectToAction(nameof(Details), new { id });
        }

        appointment.Status = AppointmentStatus.Completed;
        if (!await TrySaveAsync("Completing the appointment"))
        {
            return RedirectToAction(nameof(Details), new { id });
        }

        await SyncAndReportAsync(id, $"Appointment #{id} was marked as completed.");
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST /Appointments/RetrySync/5. Sends the saved appointment to Google Calendar again.
    [Authorize(Roles = AppointmentRoles.Staff)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RetrySync(int id)
    {
        if (!await _db.Set<Appointment>().AnyAsync(a => a.AppointmentId == id))
        {
            return NotFound();
        }
        if (!_appointments.CalendarEnabled)
        {
            TempData["Error"] = "Google Calendar sync is switched off on this server.";
            return RedirectToAction(nameof(Details), new { id });
        }

        await SyncAndReportAsync(id, "The doctor's Google Calendar is now up to date.");
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------- Who is signed in ----------

    // The signed-in user's role and, where it applies, their own patient record or doctor profile.
    private sealed record Viewer(bool IsStaff, bool IsDoctor, bool IsPatient, int? DoctorId, int? PatientId);

    private async Task<Viewer> GetViewerAsync()
    {
        var isStaff = User.IsInRole(RoleNames.Admin) || User.IsInRole(RoleNames.Receptionist);
        var isDoctor = User.IsInRole(RoleNames.Doctor);
        var isPatient = User.IsInRole(RoleNames.Patient);

        int? doctorId = null;
        if (isDoctor)
        {
            var userId = User.GetUserId();
            doctorId = await _db.Set<Doctor>()
                .Where(d => d.UserId == userId)
                .Select(d => (int?)d.DoctorId)
                .SingleOrDefaultAsync();
        }

        var patientId = isPatient ? await _patientAccess.GetOwnPatientIdAsync(User) : null;
        return new Viewer(isStaff, isDoctor, isPatient, doctorId, patientId);
    }

    // The ownership rule in one place: every query for appointments starts here.
    private IQueryable<Appointment> VisibleTo(Viewer viewer)
    {
        var appointments = _db.Set<Appointment>();
        if (viewer.IsStaff)
        {
            return appointments;
        }
        if (viewer.IsDoctor)
        {
            return appointments.Where(a => a.DoctorId == viewer.DoctorId); // null profile matches nothing
        }
        if (viewer.IsPatient)
        {
            return appointments.Where(a => a.PatientId == viewer.PatientId); // unlinked account matches nothing
        }
        return appointments.Where(a => false);
    }

    private Task<Appointment?> FindVisibleAsync(int id, Viewer viewer) =>
        VisibleTo(viewer)
            .Include(a => a.Patient)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .SingleOrDefaultAsync(a => a.AppointmentId == id);

    // 404 when the appointment does not exist, 403 when it exists but belongs to someone else.
    private async Task<IActionResult> NotVisibleResultAsync(int id) =>
        await _db.Set<Appointment>().AnyAsync(a => a.AppointmentId == id) ? Forbid() : NotFound();

    // Staff may change any active appointment; a patient only their own, and only before it starts.
    private static bool MayRescheduleOrCancel(Appointment appointment, Viewer viewer, out string? refusal)
    {
        refusal = null;
        if (!AppointmentService.IsActive(appointment.Status))
        {
            refusal = $"This appointment is {appointment.Status.ToLower()} and can no longer be changed.";
            return false;
        }
        if (!viewer.IsStaff && ClinicTime.ToLocal(appointment.StartAt) <= ClinicTime.Now)
        {
            refusal = "This appointment has already started. Please contact the clinic to change it.";
            return false;
        }
        return viewer.IsStaff || viewer.IsPatient;
    }

    // ---------- Shared steps ----------

    private async Task CheckDoctorIsFreeAsync(int doctorId, string doctorName, AppointmentTimeViewModel model, int? ignoreAppointmentId)
    {
        var clash = await _appointments.FindOverlapAsync(
            doctorId, ClinicTime.ToUtc(model.StartAt!.Value), ClinicTime.ToUtc(model.EndAt!.Value), ignoreAppointmentId);

        if (clash is not null)
        {
            ModelState.AddModelError(nameof(model.StartAt),
                $"{doctorName} already has an appointment on {Describe(ClinicTime.ToLocal(clash.StartAt), ClinicTime.ToLocal(clash.EndAt))}. Please choose another time.");
        }
    }
    
    private async Task CheckPatientIsFreeAsync(int patientId, AppointmentTimeViewModel model, int? ignoreAppointmentId)
    {
        var clash = await _appointments.FindPatientOverlapAsync(
            patientId, ClinicTime.ToUtc(model.StartAt!.Value), ClinicTime.ToUtc(model.EndAt!.Value), ignoreAppointmentId);

        if (clash is not null)
        {
            ModelState.AddModelError(nameof(model.StartAt),
                "This patient already has an appointment at this time. Please choose another time.");
        }
    }

    // Saves, turning a database refusal (e.g. a CHECK constraint) into a friendly message instead of an error page.
    private async Task<bool> TrySaveAsync(string action)
    {
        try
        {
            await _db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "{Action} failed.", action);
            ModelState.AddModelError(string.Empty, $"{action} failed. Please check the details and try again.");
            TempData["Error"] = $"{action} failed. Please try again.";
            return false;
        }
    }

    // After a successful save: update the calendar and queue the messages for the next page.
    private async Task SyncAndReportAsync(int appointmentId, string successMessage)
    {
        TempData["Success"] = successMessage;
        var warning = await _appointments.SyncCalendarAsync(appointmentId, HttpContext.RequestAborted);
        if (warning is not null)
        {
            TempData["Warning"] = warning;
        }
    }

    private async Task FillBookOptionsAsync(AppointmentBookViewModel model, Viewer viewer)
    {
        model.ChoosePatient = viewer.IsStaff;
        model.DoctorOptions = await DoctorOptionsAsync(model.DoctorId);
        if (viewer.IsStaff)
        {
            model.PatientOptions = (await _db.Patients
                    .AsNoTracking()
                    .OrderBy(p => p.LastName).ThenBy(p => p.FirstName)
                    .Select(p => new { p.PatientId, p.FirstName, p.MiddleName, p.LastName, p.Email })
                    .ToListAsync())
                .Select(p => new SelectListItem(
                    $"{FullName(p.FirstName, p.MiddleName, p.LastName)} (#{p.PatientId}, {p.Email})",
                    p.PatientId.ToString(),
                    p.PatientId == model.PatientId))
                .ToList();
        }
    }

    // Doctors whose user account is active, as "Dr. Name - Specialty".
    private async Task<IReadOnlyList<SelectListItem>> DoctorOptionsAsync(int? selectedDoctorId) =>
        (await _db.Set<Doctor>()
            .AsNoTracking()
            .Where(d => d.User.IsActive)
            .OrderBy(d => d.User.FullName)
            .Select(d => new { d.DoctorId, d.User.FullName, d.Specialty })
            .ToListAsync())
        .Select(d => new SelectListItem($"Dr. {d.FullName} - {d.Specialty}", d.DoctorId.ToString(), d.DoctorId == selectedDoctorId))
        .ToList();

    private sealed record BookableDoctor(int DoctorId, string Name);

    private async Task<BookableDoctor?> FindBookableDoctorAsync(int doctorId)
    {
        var doctor = await _db.Set<Doctor>()
            .AsNoTracking()
            .Where(d => d.DoctorId == doctorId && d.User.IsActive)
            .Select(d => new { d.DoctorId, d.User.FullName })
            .SingleOrDefaultAsync();
        return doctor is null ? null : new BookableDoctor(doctor.DoctorId, $"Dr. {doctor.FullName}");
    }

    // ---------- Mapping ----------

    // The columns the list and details pages need, read in one query (times still in UTC).
    private sealed record AppointmentRow(
        int AppointmentId, int PatientId, string FirstName, string MiddleName, string LastName,
        int DoctorId, string DoctorFullName, DateTime StartAt, DateTime EndAt, string Status,
        string? Reason, string? Notes, string CalendarSyncStatus, string? CalendarSyncError);

    private static IQueryable<AppointmentRow> ToRows(IQueryable<Appointment> query) =>
        query.Select(a => new AppointmentRow(
            a.AppointmentId, a.PatientId, a.Patient.FirstName, a.Patient.MiddleName, a.Patient.LastName,
            a.DoctorId, a.Doctor.User.FullName, a.StartAt, a.EndAt, a.Status,
            a.Reason, a.Notes, a.CalendarSyncStatus, a.CalendarSyncError));

    private AppointmentSummary ToSummary(AppointmentRow row, Viewer viewer)
    {
        var start = ClinicTime.ToLocal(row.StartAt);
        var active = AppointmentService.IsActive(row.Status);
        var started = start <= ClinicTime.Now;
        var mayChange = active && (viewer.IsStaff || (viewer.IsPatient && !started));

        return new AppointmentSummary
        {
            AppointmentId = row.AppointmentId,
            PatientId = row.PatientId,
            PatientName = FullName(row.FirstName, row.MiddleName, row.LastName),
            DoctorId = row.DoctorId,
            DoctorName = $"Dr. {row.DoctorFullName}",
            Start = start,
            End = ClinicTime.ToLocal(row.EndAt),
            Status = row.Status,
            Reason = row.Reason,
            Notes = viewer.IsPatient ? null : row.Notes, // staff notes stay internal
            CalendarSyncStatus = row.CalendarSyncStatus,
            CalendarSyncError = row.CalendarSyncError,
            CanReschedule = mayChange,
            CanCancel = mayChange,
            CanComplete = active && started && (viewer.IsStaff || (viewer.IsDoctor && row.DoctorId == viewer.DoctorId)),
            CanRetrySync = viewer.IsStaff && _appointments.CalendarEnabled
                           && AppointmentService.NeedsCalendarSync(row.CalendarSyncStatus, row.Status)
        };
    }

    private static AppointmentRescheduleViewModel ToRescheduleModel(Appointment appointment) => new()
    {
        AppointmentId = appointment.AppointmentId,
        PatientName = AppointmentService.FullName(appointment.Patient),
        DoctorName = DoctorName(appointment.Doctor),
        CurrentStart = ClinicTime.ToLocal(appointment.StartAt),
        CurrentEnd = ClinicTime.ToLocal(appointment.EndAt)
    };

    private static string DoctorName(Doctor doctor) => $"Dr. {doctor.User.FullName}";

    private static string FullName(string first, string middle, string last) =>
        string.IsNullOrEmpty(middle) ? $"{first} {last}" : $"{first} {middle} {last}";

    private static string Describe(DateTime start, DateTime end) => $"{start:ddd d MMM yyyy}, {start:HH:mm}-{end:HH:mm}";

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static string Truncate(string text, int max) => text.Length <= max ? text : text[..max];
}
