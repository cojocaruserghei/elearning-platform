# Contract: Admin UI (016)

"Admin" means a user with the Admin role, whatever other roles they hold (BR-003).

## Navigation

| Entry | Admin | Teacher | Student |
|-------|-------|---------|---------|
| Dashboard | ✅ | ✅ | ✅ |
| Courses (`/courses`) | ✅ labelled "Courses" (`navigation.allCourses`) | ✅ "My Courses" | ✅ "My Courses" |
| Browse courses (`/catalog`) | ❌ | ✅ | ✅ |
| Invitations | ❌ | ❌ | ✅ |
| Live classes | ✅ | ✅ (placeholder, unchanged) | ✅ (placeholder, unchanged) |
| Schedule | ✅ | ✅ | ✅ |
| Students (`/students`) | ❌ | ✅ | ❌ |
| Users | ✅ | ❌ | ❌ |

## Routes

| Route | Admin | Others |
|-------|-------|--------|
| `/students` | Redirect to `/` | Teacher: placeholder as today |
| `/catalog` | Redirect to `/courses` (filters dropped) | Public catalog as today |
| `/catalog/:id` | Redirect to `/courses/:id` | Public course page as today |
| `/live-classes` | `LiveClassesPage` | Placeholder as today |
| `/live-classes/:classroomId/watch` | `WatchClassroomPage` | Redirect to `/` (`RoleProtectedRoute`) |

## Courses page (Admin)

- Title "Courses"; "New course" button as today.
- Filters above the list: search box (title), status select (All, Draft, Published, Archived), teacher
  combobox (All or one teacher, searched with the existing teacher lookup).
- Address: `/courses?search=alg&status=Draft&teacherId=<id>&page=2`. Changing a filter removes `page`.
  Typing in search updates the address after 300 ms without typing.
- Each card shows the status badge and the teacher's display name ("Unknown teacher" when missing).
- No match: "No course matches these filters" with "Clear filters".

## Live classes page (Admin)

- Header "Live classes", subtitle "Sessions running right now".
- One row per live session: course title (links to the course page), session title, teacher, "Started
  at HH:mm", running time ("1 h 05 min", updated every minute), buttons **Join** and **Finish**.
- States: loading skeleton (3 rows); empty "No session is live right now"; error "Couldn't load live
  sessions" with Retry.
- Refresh: every 30 seconds, on window focus, after Finish.
- Pagination below the list when there is more than one page.

## Finish dialog (list and view-only screen)

- Title: "Finish this session?"
- Body: "{session} in {course} will end for everyone. Participants will be disconnected and any
  recording will stop. This can't be undone."
- Buttons: "Finish session" (danger, disabled while running) and "Cancel" (focused first).
- Outcomes are listed in [live-sessions-api.md](live-sessions-api.md).

## View-only screen (`/live-classes/:classroomId/watch`)

- Header: course title, session title, running time, "Watching (hidden)" badge, **Finish** and
  **Leave** buttons.
- Stage: a grid of every participant's camera and screen-share tracks; audio plays. No camera,
  microphone, screen-share or chat input controls.
- "Turn on sound" button when the browser blocks audio.
- Chat panel: read-only list of messages (author, time, text), newest at the bottom, scrolls to new ones
  when already at the bottom.
- States: "Connecting…"; "No one is sharing video yet"; "This session has ended" with "Back to live
  classes"; "Connection lost" with Retry (gets a fresh pass, then reconnects) and "Back to live classes";
  "You no longer have access" with "Back to live classes" when chat returns 403.
- Leave disconnects and goes to `/live-classes`. Finish uses the dialog above, then goes to
  `/live-classes` with the success toast.

## Translation keys (en, ro, ru)

`navigation.allCourses`, `courses.filters.*`, `courses.noMatches`, `courses.clearFilters`,
`courses.unknownTeacher`, `liveClasses.*` (title, subtitle, columns, empty, error, startedAt, runningTime,
join, finish), `liveClasses.finishDialog.*`, `liveClasses.finished`, `liveClasses.alreadyEnded`,
`liveClasses.watch.*` (badge, leave, connecting, noVideo, ended, connectionLost, turnOnSound, chatTitle,
noMessages, back).
