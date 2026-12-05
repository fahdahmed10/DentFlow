# Member 4: Photo upload and patient list (Steps 6-7)

## What each file does

| File | Role |
|---|---|
| `App/Services/PhotoStorage.cs` | Validates, saves and deletes patient photo files. One place for all photo rules. |
| `App/Program.cs` | Registers `IPhotoStorage`; `UseStaticFiles()` serves photos uploaded while the app runs. |
| `App/Models/ViewModels/PatientCreateViewModel.cs` | Optional `IFormFile? Photo` on the register form (not a database column). |
| `App/Views/Patients/Create.cshtml` | `enctype="multipart/form-data"`, the photo input, a small client-side check. |
| `App/Controllers/PatientsController.cs` | `Create` validates + saves the photo; `Index(page)` loads one page with `Skip`/`Take`. |
| `App/Models/ViewModels/PatientListViewModel.cs` | One table row (`PatientListItem`) and one page of rows with paging info. |
| `App/Views/Patients/Index.cshtml` | The patients table with thumbnails and Previous / page numbers / Next. |
| `App/wwwroot/css/site.css` | Round thumbnail and initial-circle styles. |

## How a photo travels

1. The browser posts the form (multipart) with the file.
2. `PhotoStorage.ValidateAsync` checks size (<= 2 MB), extension (.jpg/.jpeg/.png/.webp),
   content type, and the real first bytes of the file (so a renamed `.txt` is rejected).
3. `PhotoStorage.SaveAsync` writes it to `wwwroot/uploads/patients/<random-guid>.<ext>`.
4. Only the web path (`/uploads/patients/<guid>.<ext>`) is stored in `Patient.PhotoPath`.
5. The list page uses that path as `<img src>`; `UseStaticFiles()` serves it, so it still shows after a refresh.
6. If the database INSERT fails, the saved file is deleted again (no orphan files).

## Pagination

`Index(page)`: count rows, clamp `page` into 1..TotalPages, then
`OrderByDescending(PatientId).Skip((page - 1) * 10).Take(10)`. EF Core turns that into
`OFFSET`/`LIMIT`, so only 10 rows are read from PostgreSQL.

## For member 5

- Delete the photo file with `IPhotoStorage.Delete(patient.PhotoPath)` (inject it like `PatientsController` does).
- The Edit / Delete buttons in `Index.cshtml` are disabled placeholders; replace them in Steps 8-9.
- For a replacement upload: call `ValidateAsync` and `SaveAsync`, then `Delete` the old path.

## Manual test checklist

- Register a patient with a JPG: it appears in the table with a thumbnail; refresh, the thumbnail stays.
- Register without a photo: grey circle with the first letter.
- Try a `.txt` renamed to `.jpg`, a `.pdf`, and a file over 2 MB: each shows an error and nothing is saved.
- Register 11+ patients: page 2 appears; `?page=999` and `?page=-1` do not crash.

## Known limits (Phase 2 ideas)

- Photos live under `wwwroot`, so anyone who knows the exact URL can open one without logging in
  (URLs are random GUIDs, so they cannot be guessed). Phase 2 X-rays should be served through an
  `[Authorize]` action instead.