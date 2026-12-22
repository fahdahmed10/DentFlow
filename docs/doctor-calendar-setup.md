# Connect a doctor's Google Calendar

Do this once per doctor. After that, the doctor's appointments sync to their own Google calendar automatically.
Until it is done, their appointments go to the shared clinic calendar.

The doctor does part 1 and an admin does part 2. Google's menu names may differ slightly.

## Before you start (admin)

1. Run a version of DentFlow that has the **Google Calendar ID** field, with the Google settings filled in in `App/.env` (see [google-calendar-setup.md](google-calendar-setup.md)).
2. Sign in as Admin and open **Doctors → the doctor → Edit profile**.
3. Copy the service account email shown under **Google Calendar ID** and send it to the doctor.

If the page says calendar sync is off, the Google settings are missing or the key file was not found.

## Part 1: the doctor, in Google Calendar

Use a computer: the phone app does not have these sharing settings.

1. Open <https://calendar.google.com> and sign in with your own Google account.
2. On the left, next to **Other calendars**, click **+ → Create new calendar**. Name it, for example, `DentFlow appointments`, and click **Create calendar**.
3. On the left of the settings page, click the new calendar's name.
4. Under **Share with specific people or groups**, click **Add people and groups**.
5. Paste the service account email, choose a **Make changes** permission (not "Make changes and manage sharing"), and click **Send**.
6. Scroll down to **Integrate calendar** and copy the **Calendar ID**. It ends with `@group.calendar.google.com`.
7. Send that ID to the admin.

Use a separate calendar like this one so the app has no access to your personal calendar.
It still appears in your Google Calendar account, including on your phone. If it is missing there, turn it on in the phone app's calendar list.

## Part 2: the admin, in DentFlow

1. Go back to **Doctors → the doctor → Edit profile**.
2. Paste the ID into **Google Calendar ID** and click **Save**.
3. Book a test appointment for that doctor, check that it appears in their calendar, then cancel it.

Saving also moves the doctor's booked and rescheduled appointments to the new calendar. Completed ones stay in the old calendar.

## If something goes wrong

| Message | Fix |
|---|---|
| The calendar was not found or is not shared | Check the ID, and the email in part 1, step 5. If it was only just shared, wait a minute and try again |
| The calendar is shared as view-only | Change the permission to **Make changes** |
| Another doctor already uses this calendar | Each doctor needs their own calendar; check that you pasted the right ID |
| Appointments could not be added to the new calendar | Retry them from the appointments list |
| Events could not be removed from the old calendar | Delete them by hand in the old Google calendar |
