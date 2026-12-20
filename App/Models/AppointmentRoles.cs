namespace App.Models;

// Who may do what with appointments, from the permission table in the business-rules document.
// Patients are further limited to their own appointments in AppointmentsController (ownership check).
public static class AppointmentRoles
{
    // See the list and details. Doctors see their own schedule, patients their own appointments.
    public const string Viewers = RoleNames.Admin + "," + RoleNames.Receptionist + "," + RoleNames.Doctor + "," + RoleNames.Patient;

    // Book, reschedule and cancel.
    public const string Bookers = RoleNames.Admin + "," + RoleNames.Receptionist + "," + RoleNames.Patient;

    // Mark an appointment as completed after it took place.
    public const string Completers = RoleNames.Admin + "," + RoleNames.Receptionist + "," + RoleNames.Doctor;

    // Clinic staff: manage any patient's appointments and retry a failed calendar sync.
    public const string Staff = RoleNames.Admin + "," + RoleNames.Receptionist;
}
