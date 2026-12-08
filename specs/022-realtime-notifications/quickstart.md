# Quickstart: Real-Time Notifications (022)

Proves the feature end to end. Contracts: [notifications-hub.md](contracts/notifications-hub.md),
[ui.md](contracts/ui.md). Rules: [data-model.md](data-model.md), [research.md](research.md).

## Prerequisites

- Local services from `compose.yaml` (PostgreSQL, Redis, LiveKit, Mailpit), the API and the web app running.
- **Browser 1**: a Student with an Active enrollment in a course. Have at least two tabs of the app open.
- **Browser 2**: that course's Teacher. Use a second browser or a private window, so the sign-ins stay apart.
- **Browser 3** (S5 only): a second Student who is not enrolled in the course.
- The Student has clicked anywhere in each tab once, so the browser allows sound.

## Automated checks

```powershell
dotnet format EducationPlatform.slnx --verify-no-changes
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
```

From `frontend/education-platform-web`:

```powershell
npm run lint
npm run build
npm test
```

## Scenarios

### S1. Live count and list (US1, FR-001 to FR-003, SC-001)

1. The Student leaves tab A on the dashboard and opens the bell's list in tab B.
2. The Teacher adds a material to the course.
3. Within 3 seconds, without a refresh: the bell count in both tabs goes up by one, and tab B's open list
   shows the new item at the top as unread.
4. In tab B, click "Mark all read". Within 3 seconds tab A's count is 0.

### S2. Toast and sound (US2, FR-006 to FR-011, SC-003, SC-004)

1. With tab A in front, the Teacher adds another material.
2. Tab A shows a toast at the bottom (left on a wide screen) with the material icon, title and one line. One
   sound plays, not one per tab. Tab B, in the background, shows no toast.
3. Hands off: the toast closes after 5 seconds.
4. Next time, rest the pointer on the toast for 10 seconds: it stays. Move away: it closes 5 seconds later.
5. Tab to the toast: it stays while focused. Press Escape: it closes.
6. Next time, click the toast: the course's Materials tab opens and the notification is read.
7. Next time, press Close: the toast closes and the bell count still includes it.
8. The Teacher adds 5 materials quickly. Expected:
   - at most 3 toasts are on screen;
   - the sound plays no more than once every 2 seconds;
   - items within 5 minutes combine into one notification (011), and its update is announced again.
9. Turn "Notification sound" off in the bell's dropdown, in tab A. The next notification shows a toast and
   plays no sound in either tab. Turn it back on.

### S3. Join (US3, FR-013, FR-014, SC-002)

1. The Teacher starts a session of the course.
2. The Student's toast names the session and course and shows Join. Press Join: the classroom opens and the
   notification is read. Leave the classroom.
3. In the bell's list, the "session started" item shows Join while the session is live.
4. The Teacher ends the session. Within 30 seconds, or on reopening the list, the item says "You can no
   longer join this session" and has no Join.
5. Open the ended session's classroom address (the Join target from step 2): the classroom page says the
   session ended and links to the course (017).

### S4. Classroom quiet (FR-012, clarification 3)

1. The Student joins a live session in tab A. Tab B stays on the dashboard, in the background.
2. The Teacher adds a material. In tab A, no toast appears and no sound plays. In tab B, the count goes up
   and no sound plays.
3. The Student leaves the classroom. The next notification shows a toast and plays the sound again (after up
   to 12 seconds).

### S5. Privacy and sign-out (FR-015, SC-005)

1. Browser 3's Student is signed in. The Teacher adds a material. Browser 3 gets no count change, toast or
   sound.
2. Browser 1's Student signs out in tab A. In the dev tools' Network panel, the `/hubs/notifications`
   connection closes. The login page never shows a toast.

### S6. Reconnect, fallback and languages (FR-004, FR-005, FR-017, SC-006)

1. Turn on dev tools' "Offline" in tab A for 2 minutes. Meanwhile, the Teacher adds two materials, one right
   before you go back online.
2. Go back online. Within 5 seconds the count and list are right, with no duplicates. Only the material from
   the last minute is toasted.
3. Stop Redis or block `/hubs/notifications`. The count still updates within about 60 seconds, from the
   existing poll, with no error shown.
4. Switch to Romanian and Russian. The toast, Join, "You can no longer join this session", Close and "Notification sound"
   are translated.
5. Run Lighthouse (Accessibility) with a toast on screen: no failed checks (SC-007).
