# Google Calendar setup (Member 3)

One-way sync: the app creates, moves and deletes events in a doctor's test calendar.
We use a **service account**: a robot Google account with its own key file, so there is no sign-in screen and no tokens to store.

No credit card is needed. If the console offers a "free trial" or "Activate full account", close it.
Use a **personal Gmail** account: university/organization accounts often block service-account key downloads.

Google changes the console layout from time to time; menu names below may differ slightly.

## 1. Google Cloud project and API

1. Open <https://console.cloud.google.com> and sign in with your personal Gmail.
2. Project picker (top bar) → **New project** → name it `dentflow-calendar` → **Create**, then select it.
3. **APIs & Services → Library** → search **Google Calendar API** → **Enable**.

## 2. Service account and key

1. **IAM & Admin → Service Accounts → Create service account**.
2. Name: `dentflow-calendar-sync` → **Create and continue**. Skip the roles and user-access steps (it needs no project roles) → **Done**.
3. Copy its email, like `dentflow-calendar-sync@dentflow-calendar.iam.gserviceaccount.com`. You need it in step 3.
4. Open the service account → **Keys → Add key → Create new key → JSON → Create**. A `.json` file downloads.
5. Move that file **outside the repo**, for example `C:\Users\<you>\secrets\dentflow-calendar-key.json`.
   Never commit it, paste it in chat, or upload it anywhere. Anyone with this file can edit the shared calendar.
   If it leaks: delete the key on the same Keys page and create a new one.

If key creation is refused with a policy message (`disableServiceAccountKeyCreation`), the account belongs to an organization. Redo the steps with a personal Gmail.

## 3. Test calendar

1. Open <https://calendar.google.com> with the same Gmail.
2. Left panel, **Other calendars → + → Create new calendar** → name it `DentFlow – Dr. Demo` → **Create calendar**.
3. Open that calendar's **Settings → Share with specific people or groups → Add people**: paste the service account email, permission **Make changes (see private events as free/busy)** → **Send**.
   (Older layouts call it **Make changes to events**.) It is the smallest level that can create, move and delete events. "Make changes and see all event details" also works but only adds access to events someone marked private, which the app never touches. Avoid "Make changes and manage sharing".
4. On the same settings page, **Integrate calendar → Calendar ID**: copy it (ends with `@group.calendar.google.com`).

Limits to know: without Google Workspace domain-wide delegation a service account **cannot invite attendees** or send emails. Our sync only writes events to the doctor's calendar, so that is fine.

## 4. Run the console test

Add both settings to `App/.env`, the same file the web app uses (see `App/.env.example`):

```
GOOGLE_CREDENTIALS_PATH=C:/Users/<you>/secrets/dentflow-calendar-key.json
GOOGLE_CALENDAR_ID=xxxxxxxx@group.calendar.google.com
```

Then, from the repo root (Git Bash):

```bash
cd tools/CalendarSmokeTest
dotnet run
```

It creates an event tomorrow at 10:00, pauses so you can see it in Google Calendar, moves it to 11:00, pauses, then deletes it. `dotnet run -- --no-pause` runs straight through.

| Error | Usual cause |
|---|---|
| 404 Not Found | Wrong calendar ID, or the calendar is not shared with the service account email |
| 403 Forbidden | Shared with a "See …" level instead of a "Make changes" level, or Calendar API not enabled |
| 401 / invalid_grant | Key deleted or wrong file; also check the PC clock is correct |

## 5. For the team

The key is shared privately (not in git). In the app, when no key is configured the calendar sync is switched off and booking still works, so teammates can run the app without it.

## 6. One calendar per doctor

Repeat this for each doctor:

1. In the doctor's Google account, create a calendar (or use an existing one) and share it with the service account email, as in step 3.
2. Copy its **Calendar ID**. For an account's main calendar this is the Gmail address.
3. In DentFlow, sign in as Admin: **Doctors → the doctor → Edit profile → Google Calendar ID** → paste → **Save**.

Saving checks that the app may write to the calendar, then moves the doctor's open appointments there. Completed ones stay in the old calendar.
It is stored in `Doctors.ExternalCalendarId`. A doctor without one uses the default `GOOGLE_CALENDAR_ID`.
