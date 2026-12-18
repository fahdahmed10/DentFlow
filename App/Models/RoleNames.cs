namespace App.Models;

public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Doctor = "Doctor";
    public const string Receptionist = "Receptionist";
    public const string Patient = "Patient";

    // These implement the permission table in the business-rules document; PatientDeleters is the single place to change if the team lets receptionists delete.
    public const string PatientViewers = Admin + "," + Receptionist + "," + Doctor;
    public const string PatientEditors = Admin + "," + Receptionist;
    public const string PatientDeleters = Admin;
}
