# Member 4: visits, treatments, patient profile, doctor profile

| Area | Files |
|---|---|
| Visits and treatments | `ClinicalVisitsController`, `ClinicalVisitViewModels`, `Views/ClinicalVisits/*`, entities + configs |
| Patient profile | `ProfileController`, `PatientProfileViewModel`, `Views/Profile/Details.cshtml` |
| Doctor profile | `DoctorsController`, `DoctorViewModels`, `Views/Doctors/*` |

## Rules
- Visits: only Admin and Doctor may record; Receptionist can view. A doctor can only use their own Doctor record and only see their own visits.
- A visit can link to one appointment (unique index); cancelled appointments cannot have a visit.
- Treatment cost >= 0 (form + database CHECK). Deleting a visit deletes its treatments (Cascade); patients and doctors with visits cannot be deleted (Restrict).
- Times are typed in clinic time, stored in UTC, shown in clinic time (`ClinicTime`).
- Patient profile: a patient opens only their own (`IPatientAccess`). Patients do not see clinical notes.
- Doctor profile: all logged-in users view; license number and email for staff only; only Admin edits.

## Manual test checklist
- Doctor login: Record visit with 2 treatments -> details page shows both and the total.
- From an appointment row on the profile, "Record visit" pre-fills patient, doctor and date; a second try shows "already recorded".
- Patient login: sees own profile only (another id -> Access denied); no notes, no Record visit/Edit buttons.
- Receptionist: Edit patient button works; Admin: Edit doctor works; duplicate license is rejected.