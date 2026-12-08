# Quickstart: Enrolled Student Course View (021)

## Prerequisites

- Local services, the API and the web app running as usual.
- Sample data: a Published course with a description and a cover, and in it:
  - a Completed session with chat, a Scheduled session, and later a Live one (started by the teacher);
  - two materials added on different days;
  - two Ready recordings and one Processing recording (or Failed);
  - three FAQ items.
- Users: the course's Teacher, an Admin, a Student with an Active enrollment, and a Student who withdrew.

## Automated checks

From `frontend/education-platform-web`:

```powershell
npm run lint
npm run build
npm test
```

The backend gates in AGENTS.md still pass (nothing in `src/` or `tests/` changes).

## Scenarios

### S1. Who sees it (FR-001, FR-002, SC-005)

1. As the enrolled Student, open the course: the two-column workspace from the design is shown.
2. As the Teacher and as the Admin: the management view, as before.
3. As the withdrawn Student: today's single-column view with the banner on top.

### S2. Header and Up next (US1)

1. The header shows Enrolled, the title, Published, and "N sessions · 2 materials · 2 recordings" (ready only).
2. With only Scheduled sessions ahead, "Up next" shows the earliest one and says it can be joined once the
   teacher starts it; there is no Join button.
3. Start that session as the Teacher, then refocus the Student's tab: "Up next" shows Live and Join session,
   which opens the classroom.
4. In a course with no Live or Scheduled session, "Up next" says no session is planned.

### S3. Tabs (US2, FR-009, FR-010, SC-004)

1. Overview is selected; the Completed session has View chat.
2. Materials, Recordings and FAQ show the same lists and actions as before, with counts 2, 3 and 3.
3. With focus on the tab list, ArrowRight, ArrowLeft, Home and End move between tabs.
4. Open `?tab=materials`, `?tab=recordings`, `?tab=faq` and `?tab=sessions`: the right tab (Overview for
   `sessions`) is selected and in view. `?tab=bogus` opens Overview.
5. Pick Recordings and reload: Recordings is still selected.

### S4. Quick access (US3)

1. "Watch latest recording" opens the newer Ready recording, never the processing one.
2. "Download" names the newer material, shows its type and size, and downloads it.
3. In a course with no Ready recording and no material, the card is not shown.

### S5. States and layout (FR-015, FR-016, edge cases)

1. Block the recordings request in the browser's dev tools: only the Recordings tab and its Quick access
   entry show the error with Retry; everything else works.
2. At a width under 1024 px the side column moves below the main column, and the tab list scrolls sideways.
3. A course without a cover shows the placeholder in the side column; without a description, "About this
   course" says so.

### S6. Languages and keyboard (FR-017, SC-006, SC-007)

1. Switch to Romanian and Russian: every new label is translated and the counts use the right plural form
   (for example 1, 2, 5 and 21 sessions).
2. Go through the page with Tab only: every link, tab and button is reachable and has a visible focus ring.
3. Run Lighthouse (browser dev tools, Accessibility only) on the page: no failed checks (SC-007).
