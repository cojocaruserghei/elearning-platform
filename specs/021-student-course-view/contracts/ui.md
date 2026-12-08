# UI Contract: Enrolled Student Course View (021)

No API contract changes. This file is the contract for the page. The design reference is
[`specs/design/student_enrolledcourse_view.html`](../../design/student_enrolledcourse_view.html); its layout,
order and labels apply, in the app's existing colors, fonts and icons (FR-018).

## Who gets which view (`/courses/:id`)

| Viewer | View |
|--------|------|
| Course owner, Admin | `CourseManagementView` with the banner above it (unchanged) |
| Enrollment `Active` | `EnrolledCourseView` (this contract) |
| Enrollment loading | page skeleton |
| Any other enrollment status, not enrolled, enrollment read failed | today's `CourseStudentView` layout with the banner above it (unchanged) |

## Layout

```text
EnrolledCourseView
├── EnrolledCourseHeader
│   ├── "← Back to courses" (link to /courses)          ── "Enrolled" badge (right)
│   ├── <h1> title · StatusBadge(course.status)
│   └── counts: "{n} sessions · {n} materials · {n} recordings" (ready only; each hidden until loaded)
└── grid (lg: 12 columns; below lg: one column, main first)
    ├── main (lg: 8)
    │   ├── "About this course" card: MarkdownContent(description) or courses.noDescription
    │   └── EnrolledCourseTabs card
    │       ├── tablist "Course content": Overview | Materials (n) | Recordings (n) | FAQ (n)
    │       └── tabpanel: SessionsOverview | MaterialsSection asTab | RecordingsSection asTab | FaqSection asTab
    └── side (lg: 4, sticky)
        ├── CourseSideCover: CourseCover(coverUrl, card) + "Course status" / "Active enrollment"
        ├── UpNextCard
        └── QuickAccessCard (hidden when empty)
```

## Components

### `EnrolledCourseTabs`

- Tab values: `overview` (default), `materials`, `recordings`, `faq`. Read from `?tab=`; `sessions` and
  unknown values read as `overview`. Selecting Overview removes `tab` from the address; other tabs set it.
  Changes use `replace`.
- Keyboard: ArrowLeft and ArrowRight move and select with wrap-around; Home and End go to the first and last
  tab. Only the selected tab has `tabIndex=0`.
- ARIA: `role="tablist"` with `aria-label`, `role="tab"` with `id`, `aria-selected`, `aria-controls`;
  `role="tabpanel"` with `aria-labelledby` and `tabIndex=0`.
- Count chips show once their query has loaded; they are hidden while loading and after an error.
- With a `tab` in the address on first load, the card is scrolled into view once.

### `SessionsOverview`

Today's session rows, unchanged in content: title, `formatSessionTime(startsAt) – formatTimeOfDay(endsAt)`,
`StatusBadge`, and `SessionClassroomLink` (Join on Live, View chat on Completed with chat). States:
skeleton, `sessions.loadError` with Retry, `sessions.empty`.

### `UpNextCard`

| State | Content |
|-------|---------|
| Live session | "Up next" label, title, time range, Live badge, Join session (`SessionClassroomLink`) |
| Scheduled session | label, title, time range, Scheduled badge, `courses.enrolled.upNext.joinWhenStarted` |
| None | label, `courses.enrolled.upNext.none` |
| Sessions loading / failed | skeleton / `sessions.loadError` with Retry |

### `QuickAccessCard`

- "Watch latest recording": a link to `/recordings/{id}`, with the length (`formatDuration`) as its sub-line.
- "Download {material name}": uses `useDownloadMaterial`, like the Materials list. Sub-line `{TYPE} · {size}`
  (`formatBytes`). It shows the same pending and failed states as the list's Download.
- Each entry is left out when its source is empty, still loading or failed; the card is hidden when both are.

## Translation keys (en, ro, ru)

New keys under `courses.enrolled`:

| Key | en |
|-----|----|
| `badge` | Enrolled |
| `about` | About this course |
| `tabsLabel` | Course content |
| `tabs.overview` | Overview |
| `tabs.materials` | Materials |
| `tabs.recordings` | Recordings |
| `tabs.faq` | FAQ |
| `counts.sessions_one` / `_other` | {{count}} session / {{count}} sessions |
| `counts.materials_one` / `_other` | {{count}} material / {{count}} materials |
| `counts.recordings_one` / `_other` | {{count}} recording / {{count}} recordings |
| `courseStatus` | Course status |
| `activeEnrollment` | Active enrollment |
| `upNext.label` | Up next |
| `upNext.joinWhenStarted` | You can join once the teacher starts the session. |
| `upNext.none` | No session is planned yet. |
| `quickAccess.title` | Quick access |
| `quickAccess.latestRecording` | Watch latest recording |
| `quickAccess.downloadMaterial` | Download {{name}} |

ro and ru add the `_few` (ro, ru) and `_many` (ru) plural forms. Existing keys are reused for everything else
(`courses.backToCourses`, `courses.noDescription`, `sessions.*`, `materials.*`, `recordings.*`, `faq.*`).
