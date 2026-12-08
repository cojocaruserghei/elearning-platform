# Contract: UI (018)

## Navigation and routes

| Item | Admin (any other roles) | Teacher | Student | Teacher + Student |
|------|-------------------------|---------|---------|-------------------|
| `/live-classes` label | "Live Classes" (016 page) | "Live Now" | "Live Now" | "Live Now" |
| `/live-classes` page | `LiveClassesPage` (016) | `LiveNowPage` | `LiveNowPage` | `LiveNowPage` |
| `/students` | redirected (016) | `StudentsPage` | not in menu; redirected | `StudentsPage` |

The route path stays `/live-classes`. The header title and subtitle follow the label.

## LiveNowPage

1. **Live section** ("Live now"):
   - Skeleton while loading.
   - Each item shows course title, session title, "Started at HH:mm", running time (`runningTimeLabel`),
     a "Teaching" badge when `isTeaching`, and Join → `/classrooms/{liveClassroomId}`.
   - Empty: "No session is live right now".
2. **Upcoming section** ("Next 7 days"):
   - Groups headed "Today", "Tomorrow", then the weekday and date (for example "Wednesday, 9 December").
   - Each item shows the hours "14:00–15:30", the duration "1 h 30 min", session title, course title (a
     link to `/courses/{courseId}`) and a "Teaching" badge.
   - A session ending on a later local date shows "14:00 – 01:00 (10 Dec)".
   - Start appears when `isTeaching` and now ≥ `startWindowOpensAt`, and is disabled while pending.
   - The list ends with "See later sessions in the Schedule" → `/schedule`.
   - Empty: "No sessions in the next 7 days" with links to the Schedule and to My courses.
3. **Refresh and errors**: the page refreshes every 60 s and on window focus. An error shows a message
   with Retry and keeps any data already shown.

## StudentsPage

- **Toolbar**:
  - Search box ("Search by name", debounced 300 ms).
  - Course select ("All courses" plus `courses`, archived ones marked).
  - Status select (All / Enrolled / Left).
  - "Clear filters", shown when any filter is set.
- **Rows**:
  - Avatar (or initials), name (link to `/users/{studentId}`), the email when present (Admins only), and an "Inactive" badge when
    `!isActive`.
  - "Since {firstEnrolledAt date}".
  - Course chips, each showing title, "Enrolled" or "Left", and "Archived".
- **Paging and states**:
  - Previous / Next, with "Page x of y" when `totalPages > 1`.
  - Skeleton rows while loading.
  - "No students yet" with a link to My courses when there are no students and no filters.
  - "No student matches" with Clear filters when filters leave nothing.
  - An error shows a message with Retry.
- **Read only**: no action buttons.

## Translations (en, ro, ru)

These keys are new:

- `navigation.liveNow`
- `liveNow.*`: title, subtitle, sections, empty states, Today, Tomorrow, duration formats, Start, Join,
  Teaching, "See later sessions…"
- `students.*`: title, subtitle, search, filters, statuses, Inactive, Archived, Since, empty states,
  "removed by you"

Start refusals reuse the existing session-action messages.
