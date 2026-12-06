# Contract: `/schedule` page

**Owner**: Frontend. Uses [my-course-sessions-api.md](./my-course-sessions-api.md). Rules for the date
math are in [research.md](../research.md) R4–R6.

## Route

- `/schedule`, inside `ProtectedRoute` (every role). It replaces the `PlaceholderPage`.
- Query string: `view=month|week` and `date=YYYY-MM-DD` (local). Unknown values fall back to the
  defaults: `month` (or `week` below 768 px) and today.

## Toolbar

| Control | Behaviour |
|---------|-----------|
| Previous / Next | Month: ±1 month. Week: ±7 days. Narrow week: ±1 day. Labels say what they move by |
| Today | Moves the anchor to today |
| Month / Week | Switches the view; keeps the anchor |
| Title | Month: "December 2026". Week: the date range. Both use the active UI language |
| Time zone label | "Times in Europe/Chisinau (EET)": the browser zone and its short name (FR-003) |

## Data

- **Request**: one per visible range, `from = requestFrom`, `to = requestTo`, with
  `status=Scheduled&status=Live`.
- **Query key**: `scheduleKeys.range(from, to)`.
- **Refresh**: `refetchInterval: 60_000`, `refetchIntervalInBackground: false`. `placeholderData` keeps
  the previous range on screen while the next one loads.
- **Display filter**: show a session when it is Live, or Scheduled with `endsAt` after now.

## Session entry

- **Content (US1 AC2)**: course title, session title, local start–end time and teacher display name.
- **Labels**:
  - "Live", when Live, with a highlighted style.
  - "Teaching", when `isTeaching` is true and the caller also has the Student role or is an Admin. A
    Teacher-only user teaches every entry, so the label is left off.
- **Click or Enter**: go to `/courses/{courseId}` (FR-006).
- **Join**: shown only when the session is Live, `liveClassroomId` is set and
  `classroomPath(liveClassroomId)` is not null. Today it is always null (004 Gap 12), so Join is hidden
  (US2 AC3). It goes to that path and doesn't trigger the entry's click.
- **Accessible name**: "{course}: {session}, {start}–{end}, {status}".

## Month view

- **Grid**: 6 weeks × 7 days, starting on the locale's first day of the week. Days outside the month
  are dimmed.
- **Day cell**: at most 3 entries, then "+{n} more", which opens that day in week view (or day view
  when narrow).
- A session appears on its local start day only.

## Week view

- **Grid**: a 24-hour time grid with 7 columns (1 below 768 px), scrolled to the earlier of 07:00 and
  the first session.
- **Sessions crossing midnight**: split into one block per day, with "continues" markers.
- **Overlaps**: overlapping blocks share their column width.
- **Now line**: shown on today's column.

## States

| State | What shows |
|-------|------------|
| Loading (first load) | A skeleton of the current grid |
| Error | "We couldn't load your schedule." with Retry. Any data already loaded stays visible |
| Empty (nothing shown in the visible range) | "No sessions planned" and a link to `/courses` ("My courses"). For a range that is already over: "Past sessions aren't shown." instead of the link |

## Translation keys (en, ro, ru)

`schedule.title`, `schedule.views.{month,week}`, `schedule.nav.{previousMonth,nextMonth,previousWeek,
nextWeek,previousDay,nextDay,today}`, `schedule.timeZone` (`{{zone}}`), `schedule.live`,
`schedule.teaching`, `schedule.join`, `schedule.more` (plural `{{count}}`), `schedule.continues`,
`schedule.sessionLabel` (`{{course}}`, `{{session}}`, `{{start}}`, `{{end}}`, `{{status}}`),
`schedule.empty.{title,link,past}`, `schedule.loadError`; Retry reuses `common.retry`. Month and weekday names
come from `Intl` in the active language (FR-007). Plurals follow the existing forms: en `_one`/`_other`;
ro `_one`/`_few`/`_other`; ru `_one`/`_few`/`_many`/`_other`.
