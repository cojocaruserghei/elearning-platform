# Research: Enrolled Student Course View (021)

## R1. Where the view is chosen

**Decision**: `CoursePage` keeps choosing between the management view (owner or Admin) and
`CourseStudentView`. `CourseStudentView` reads the viewer's enrollment (`useMyCourseEnrollment`, already called
there) and:

- renders the new `EnrolledCourseView` when the enrollment is Active;
- renders today's layout for any other status, for "not enrolled" (404) and when the enrollment can't be read;
- shows the page skeleton while the enrollment is loading, so the page does not flash today's layout first.

The choice depends on the enrollment, not on the role name: a user with both Teacher and Student roles who is
enrolled in another teacher's course is there as a student, and the server already treats them that way.

**Rationale**: the decision stays where the enrollment is already read. The server keeps deciding what each
user may read, so a wrong client-side choice can only show the wrong layout, never extra data (FR-003).

**Alternatives considered**: a separate route for enrolled students (breaks every existing `/courses/:id`
link); deciding in `CoursePage` (would read the enrollment for owners and Admins too).

## R2. Tab state and keyboard

**Decision**: a small hook, `use-tab-param`, in `features/courses/hooks/`. It reads `?tab=`, maps unknown values
to the default tab, writes the tab with `replace` (so the Back button leaves the page instead of stepping
through tabs, as in the management view), and handles ArrowLeft, ArrowRight, Home and End with roving
`tabIndex`. The markup follows the WAI-ARIA tabs pattern: `role="tablist"`, `role="tab"` with
`aria-selected` and `aria-controls`, `role="tabpanel"` with `aria-labelledby`.

**Rationale**: the management view already uses this model, so keyboard users get the same behavior on both
views (FR-010). Only the inactive panels are unmounted, so a tab's data is not refetched each time.

**Alternatives considered**: refactoring `CourseManagementView` onto the hook now (its tabs also guard unsaved
edits; left for later); keeping the tab in component state only (fails FR-009 and SC-004).

## R3. Tab values and old links

**Decision**: the values are `overview` (default, never written to the address), `materials`, `recordings`
and `faq`. `sessions` is read as `overview`, because the session notifications link to `?tab=sessions`
(`notification-target.ts`). Any other value opens Overview. When a link names a tab, the tab card is scrolled
into view once, as the old sections were.

**Rationale**: every link sent today keeps working (SC-004) without changing notifications.

**Alternatives considered**: a `sessions` tab name (the design calls the tab Overview); rewriting
notification links (old notifications in the bell would still carry `sessions`).

## R4. "Up next"

**Decision**: a pure function `upNextSession(sessions)`:

1. the Live session with the earliest start, if any;
2. otherwise the Scheduled session with the earliest start;
3. otherwise none.

Cancelled and Completed sessions are never "up next". The card reuses `SessionClassroomLink` for Join, so the
rule stays "Live only" (017). A Scheduled session shows "You can join once the teacher starts the session".

**Rationale**: matches FR-012 and FR-013 and the edge case of several Live sessions. Reusing the link keeps one
join rule in the app.

**Alternatives considered**: a Join button on Scheduled sessions that opens a waiting page (new behavior the
spec rules out).

## R5. Counts, Quick access and freshness

**Decision**:

- **Header counts**: sessions = every session shown in Overview; materials = the materials the Student gets
  (Clean only, as today); recordings = Ready recordings only.
- **Tab counts**: the number of items each tab lists (Recordings includes processing ones, as today; FAQ
  counts questions).
- **Quick access**: the newest Ready recording by start time, and the material with the latest `uploadedAt`.
  The file type is the file name's extension in capitals (for example `DOCX`), shown with `formatBytes`.
- **Freshness**: the same queries and cache settings as today. A session that goes live shows up when the
  page refetches (window focus, revisiting), as today; the "Session started" notification links to the
  classroom directly.
- **Plurals**: counts use i18next plural keys (`_one`, `_few`, `_many`, `_other` for ro and ru).

**Rationale**: no new requests or polling, so the page costs the server exactly what today's page costs.

**Alternatives considered**: polling sessions while one is about to start (new load the spec does not ask
for); a server-side summary endpoint (backend work for numbers the client already has).

## R6. The cover

**Decision**: `CoursePage` draws the banner only above the management view. `CourseStudentView` draws it above
today's layout for non-enrolled viewers. `EnrolledCourseView` draws the cover at `card` size in the side
column, with the "Active enrollment" line under it. `CourseCover` already shows the placeholder when there is
no cover.

**Rationale**: the design puts the cover in the side column (spec Assumptions); the other views stay as they
are. `card` size is enough for a column about 380 px wide.

**Alternatives considered**: the `banner` size in the side column (larger download for no visible gain).

## R7. Reusing the content sections

**Decision**: `MaterialsSection` and `FaqSection` get an `asTab` option like `RecordingsSection` already has:
in a tab the heading is visually hidden and the `id` used for scrolling is dropped. Their loading, empty and
error states stay as they are, so each tab fails on its own (FR-016). The tabs show counts from the same
queries (TanStack Query shares the cache, so no extra requests).

**Rationale**: FR-008 asks for the same content and actions as today, and reuse guarantees it.

**Alternatives considered**: new list components drawn after the design's rows (duplicates download, delete
guards and error handling).

## R8. Layout and look

**Decision**: Tailwind with the app's existing classes (slate text, white cards with `rounded-xl border
border-slate-200`, `StatusBadge`, lucide icons). From `lg` up: a 12-column grid, main column 8, side column 4,
the side column `lg:sticky lg:top-6`. Below `lg`: one column, main first (clarification). The tab list
scrolls sideways (`overflow-x-auto`). Long titles use `break-words`; file names use `truncate` with the full
name in `title`.

**Rationale**: FR-015 and FR-018; the same breakpoints the app uses elsewhere.

**Alternatives considered**: the design's fonts and palette (declined in clarification).
