---

description: "Task list for 021: enrolled student course view"
---

# Tasks: Enrolled Student Course View

**Input**: Design documents from `/specs/021-student-course-view/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/ui.md, quickstart.md

**Tests**: Included. Constitution Principle VI expects tests for new behavior; plan.md lists Vitest tests for
the derived values (`enrolled-course.ts`), the tab hook and the new view. No backend tests change, because
no backend code changes.

**Organization**: Tasks are grouped by user story so each story can be built and checked on its own. Every
story leaves the enrolled Student with all of today's content: US1 keeps today's sections stacked in the main
column, and US2 moves them into tabs.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on unfinished tasks)
- **[Story]**: US1–US3 from spec.md
- Paths are from the repository root; `web/` below means `frontend/education-platform-web/src/`, and task
  descriptions spell out the full path

## Commands

```powershell
# frontend (from frontend/education-platform-web)
npm run lint
npm run build
npm test
# backend gates (nothing in src/ or tests/ changes; run before finishing, per AGENTS.md)
dotnet format EducationPlatform.slnx --verify-no-changes
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
```

---

## Phase 1: Setup

**Purpose**: the new text, used by every story.

- [X] T001 [P] Add the `courses.enrolled.*` keys from specs/021-student-course-view/contracts/ui.md "Translation keys" to frontend/education-platform-web/src/i18n/locales/en/translation.json (plural keys `_one` and `_other`)
- [X] T002 [P] Add the same `courses.enrolled.*` keys in Romanian to frontend/education-platform-web/src/i18n/locales/ro/translation.json, with `_one`, `_few` and `_other` plural forms for the counts
- [X] T003 [P] Add the same `courses.enrolled.*` keys in Russian to frontend/education-platform-web/src/i18n/locales/ru/translation.json, with `_one`, `_few`, `_many` and `_other` plural forms for the counts

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: the pure helpers and the tab hook that the stories build on.

**⚠️ CRITICAL**: No user story work starts until this phase is complete.

- [X] T004 [P] Write tests for frontend/education-platform-web/src/features/courses/enrolled-course.ts in frontend/education-platform-web/src/features/courses/enrolled-course.test.ts, covering data-model.md `EnrolledCourseTab` (`sessions`, `overview`, null and unknown values map to `overview`), `upNextSession` (earliest Live first, then earliest Scheduled, never Completed or Cancelled, null when none), `CourseCounts` (`readyRecordings` counts Ready only; `null` for a part that has not loaded) and `QuickAccess` (`latestRecording` is the newest Ready one, `latestMaterial` the newest by `uploadedAt`, `materialType` from the file extension, empty without one)
- [X] T005 Implement `parseEnrolledCourseTab`, `upNextSession`, `courseCounts` and `quickAccess` as pure functions in frontend/education-platform-web/src/features/courses/enrolled-course.ts per data-model.md `EnrolledCourseTab`, `upNextSession`, `CourseCounts` and `QuickAccess` and research.md R3–R5, until T004 passes
- [X] T006 [P] Write tests for the tab hook in frontend/education-platform-web/src/features/courses/hooks/use-tab-param.test.tsx: reads `?tab=` through a parser, writes with `replace`, removes the parameter for the default tab, keeps other query parameters, and ArrowLeft, ArrowRight (both wrapping), Home and End select and focus the right tab (research.md R2)
- [X] T007 Implement `useTabParam` in frontend/education-platform-web/src/features/courses/hooks/use-tab-param.ts (the active tab, `select(tab)`, an `onKeyDown` handler and tab refs for focus), following the management view's keyboard model without changing frontend/education-platform-web/src/features/courses/components/CourseManagementView.tsx, until T006 passes

**Checkpoint**: helpers and hook tested; the stories can start.

---

## Phase 3: User Story 1 - See the course at a glance and join the next session (Priority: P1) 🎯 MVP

**Goal**: an enrolled Student gets the design's header, "About this course", the side column with the cover
and "Up next", while today's sessions, materials, FAQ and recordings stay in the main column. Everyone else
keeps today's page.

**Independent Test**: quickstart.md S1 and S2. As the enrolled Student the workspace and "Up next" appear;
as the Teacher, the Admin and a withdrawn Student the page is unchanged.

### Tests for User Story 1

- [X] T008 [P] [US1] Write tests in frontend/education-platform-web/src/features/courses/components/enrolled/UpNextCard.test.tsx: a Live session shows Join session linking to its classroom; a Scheduled one shows its title, time and the "join once the teacher starts" text with no Join; no session shows the "no session planned" text; a failed sessions query shows the error with Retry
- [X] T009 [P] [US1] Write tests in frontend/education-platform-web/src/features/courses/components/CourseStudentView.test.tsx for who sees which view (contracts/ui.md "Who gets which view"): Active enrollment shows the workspace (Enrolled badge, About this course); Withdrawn, not enrolled (404) and a failed enrollment read show today's layout with the banner; while the enrollment loads only the skeleton shows
- [X] T010 [P] [US1] Write tests in frontend/education-platform-web/src/features/courses/components/enrolled/EnrolledCourseView.test.tsx: the header shows the title, the course status and the counts per data-model.md `CourseCounts` (recordings counts Ready only; a count is hidden until its query loads and after it fails); About this course shows the description or `courses.noDescription`; the side column shows the cover placeholder without a cover and "Active enrollment"

### Implementation for User Story 1

- [X] T011 [P] [US1] Create frontend/education-platform-web/src/features/courses/components/enrolled/EnrolledCourseHeader.tsx: back link to /courses, Enrolled badge, `<h1>` title with `StatusBadge`, and the counts line using the `courses.enrolled.counts.*` plural keys (contracts/ui.md "Layout")
- [X] T012 [P] [US1] Create frontend/education-platform-web/src/features/courses/components/enrolled/CourseSideCover.tsx: `CourseCover` at `card` size with the course's `coverUrl`, and the "Course status / Active enrollment" line (research.md R6)
- [X] T013 [P] [US1] Create frontend/education-platform-web/src/features/courses/components/enrolled/UpNextCard.tsx per contracts/ui.md "UpNextCard", using `upNextSession` and reusing `SessionClassroomLink` for Join, until T008 passes
- [X] T014 [P] [US1] Create frontend/education-platform-web/src/features/courses/components/enrolled/SessionsOverview.tsx: today's session rows moved out of CourseStudentView.tsx unchanged (title, time range, `StatusBadge`, `SessionClassroomLink`), with the loading, error-with-Retry and empty states (contracts/ui.md "SessionsOverview")
- [X] T015 [US1] Create frontend/education-platform-web/src/features/courses/components/enrolled/EnrolledCourseView.tsx: the header, then the grid (main `lg:col-span-8`, side `lg:col-span-4 lg:sticky`, one column below `lg` with the main column first); the main column holds About this course, `SessionsOverview`, `MaterialsSection`, `FaqSection` and `RecordingsSection` stacked as today; the side column holds `CourseSideCover` and `UpNextCard`; counts come from `courseCounts` over the existing query hooks (research.md R8), until T010 passes
- [X] T016 [US1] Update frontend/education-platform-web/src/features/courses/components/CourseStudentView.tsx: show the skeleton while the enrollment loads, render `EnrolledCourseView` for an Active enrollment, and otherwise today's layout with the banner `CourseCover` drawn above it (research.md R1, R6), until T009 passes
- [X] T017 [US1] Update frontend/education-platform-web/src/pages/CoursePage.tsx so the banner `CourseCover` is drawn only above `CourseManagementView` (the student path now draws its own cover), update its doc comment, and update frontend/education-platform-web/src/pages/CoursePage.test.tsx: its 019 test "shows a Student the banner and the student view" must now check that an enrolled Student gets the card-size cover in the side column and a non-enrolled one still gets the banner

**Checkpoint**: US1 works on its own; the enrolled Student has the new header and side column and all of
today's content.

---

## Phase 4: User Story 2 - Browse sessions, materials, recordings and FAQ in tabs (Priority: P1)

**Goal**: the stacked sections become one tab card with Overview, Materials, Recordings and FAQ, kept in the
address, with counts, keyboard support and the old `?tab=` links working.

**Independent Test**: quickstart.md S3.

### Tests for User Story 2

- [X] T018 [P] [US2] Write tests in frontend/education-platform-web/src/features/courses/components/enrolled/EnrolledCourseTabs.test.tsx: Overview is selected by default; `?tab=materials`, `?tab=recordings` and `?tab=faq` select their tab; `?tab=sessions` and `?tab=bogus` select Overview; choosing Overview removes `tab` from the address; the tabs show their counts once loaded and none while loading or after an error; tab, tabpanel, `aria-selected` and `aria-controls` are set (contracts/ui.md "EnrolledCourseTabs")

### Implementation for User Story 2

- [X] T019 [P] [US2] Add an `asTab` option to frontend/education-platform-web/src/features/materials/components/MaterialsSection.tsx like `RecordingsSection` has: in a tab the heading is `sr-only` and the `id="materials"` scroll target is dropped (research.md R7)
- [X] T020 [P] [US2] Add the same `asTab` option to frontend/education-platform-web/src/features/faq/components/FaqSection.tsx
- [X] T021 [US2] Create frontend/education-platform-web/src/features/courses/components/enrolled/EnrolledCourseTabs.tsx using `useTabParam` with `parseEnrolledCourseTab`: the tab list labelled `courses.enrolled.tabsLabel`, count chips from `courseCounts`, only the selected panel mounted (`SessionsOverview`, `MaterialsSection asTab`, `RecordingsSection asTab`, `FaqSection asTab`), and the card scrolled into view once when the address names a tab on first load (research.md R2, R3), until T018 passes
- [X] T022 [US2] Update frontend/education-platform-web/src/features/courses/components/enrolled/EnrolledCourseView.tsx to replace the stacked sections with `EnrolledCourseTabs`, and extend EnrolledCourseView.test.tsx with one check that a `?tab=recordings` link opens the Recordings tab
- [X] T023 [US2] Remove the `?tab=` scroll effect from the enrolled path of frontend/education-platform-web/src/features/courses/components/CourseStudentView.tsx (the tabs handle it now) and update its doc comment; today's non-enrolled layout is unchanged

**Checkpoint**: US1 and US2 work together; all four tabs and the old links work.

---

## Phase 5: User Story 3 - Reach the latest recording and material in one click (Priority: P2)

**Goal**: the "Quick access" card in the side column.

**Independent Test**: quickstart.md S4.

### Tests for User Story 3

- [X] T024 [P] [US3] Write tests in frontend/education-platform-web/src/features/courses/components/enrolled/QuickAccessCard.test.tsx: "Watch latest recording" links to `/recordings/{id}` of the newest Ready recording with its length; a Processing recording is never offered; "Download {name}" calls the material download with `{TYPE} · {size}` and shows the pending and failed states; an entry is left out when its source is empty, loading or failed; the card is hidden when both are (data-model.md `QuickAccess`)

### Implementation for User Story 3

- [X] T025 [US3] Create frontend/education-platform-web/src/features/courses/components/enrolled/QuickAccessCard.tsx per contracts/ui.md "QuickAccessCard", using `quickAccess`, `formatDuration`, `formatBytes` and `useDownloadMaterial`, until T024 passes
- [X] T026 [US3] Add `QuickAccessCard` below `UpNextCard` in the side column of frontend/education-platform-web/src/features/courses/components/enrolled/EnrolledCourseView.tsx

**Checkpoint**: all three stories work.

---

## Phase 6: Polish & Quality Gates

- [X] T027 Check the page at widths of 375, 768 and 1280 px against the design and FR-015: columns stack below `lg` with the main column first, the tab list scrolls sideways, long titles and file names wrap or shorten with the full text available; at 1280 × 800 with a 600-character description, the title, counts, About this course and Up next are visible without scrolling and Join session is one click (SC-001, SC-003); fix any issue in the enrolled components
- [X] T028 Run the browser's Lighthouse accessibility audit on the enrolled course page (desktop and mobile) and fix every failed check in the enrolled components, then record the result in the Notes section of specs/021-student-course-view/tasks.md (SC-007)
- [X] T029 [P] Check that every new key exists in en, ro and ru with the right plural forms, and that no NBSP character was added to frontend/education-platform-web/src/i18n/locales/*/translation.json
- [X] T030 Run `npm run lint`, `npm run build` and `npm test` from frontend/education-platform-web, then the backend gates in the Commands section, and fix any failure
- [X] T031 Run specs/021-student-course-view/quickstart.md S1–S6 against the running API and web app, and record the results in the Notes section of specs/021-student-course-view/tasks.md

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: no dependencies; T001–T003 run in parallel.
- **Foundational (Phase 2)**: after Setup; blocks every story. T004 → T005 and T006 → T007, the two pairs in
  parallel.
- **US1 (Phase 3)**: after Phase 2. The MVP.
- **US2 (Phase 4)**: after US1, because it replaces the stacked sections inside `EnrolledCourseView` (T015).
- **US3 (Phase 5)**: after US1 (it adds to the side column of T015). It does not depend on US2, so US2 and US3
  can be built in parallel by working on different files until T022 and T026, which both edit
  EnrolledCourseView.tsx and must run one after the other.
- **Polish (Phase 6)**: after the stories that will ship.

### Within Each Story

- Tests first; they fail until the implementation task that names them is done.
- Leaf components (header, cover, cards, sections) before the view that assembles them.
- The view before the switch in `CourseStudentView` (T016 after T015).

### Ownership (AGENTS.md)

All tasks are Frontend-agent work in `frontend/education-platform-web/`. No `src/` or `tests/` file changes, so
there is no API hand-off.

## Parallel Example: User Story 1

```text
T008 UpNextCard.test.tsx     T009 CourseStudentView.test.tsx     T010 EnrolledCourseView.test.tsx
T011 EnrolledCourseHeader    T012 CourseSideCover    T013 UpNextCard    T014 SessionsOverview
then T015 EnrolledCourseView → T016 CourseStudentView → T017 CoursePage
```

## Parallel Example: User Story 2

```text
T018 EnrolledCourseTabs.test.tsx    T019 MaterialsSection asTab    T020 FaqSection asTab
then T021 EnrolledCourseTabs → T022 EnrolledCourseView → T023 CourseStudentView cleanup
```

## Implementation Strategy

### MVP First (User Story 1)

1. Phase 1 and Phase 2.
2. Phase 3 (US1). Stop and check quickstart.md S1 and S2: enrolled Students get the header, About, cover and
   Up next with all of today's content below; nobody else sees a change.

### Incremental Delivery

1. US1: the workspace and Up next (MVP).
2. US2: the tab card replaces the stacked sections.
3. US3: Quick access.
4. Polish: responsive check, translations, gates, quickstart.

## Notes

- Line endings: CRLF for spec docs and translation JSON (2-space indent). Frontend TS/TSX keep each file's
  existing endings; new TS/TSX files are LF, with 4-space indent, no semicolons and single quotes.
- No backend change: if a task seems to need one, stop and update the plan first (Backend owns the API).

### Implementation results (2026-12-08)

- **Deviation from contracts/ui.md:** the course title is an `<h2>` and the cards use `<h3>`, because
  `AppHeader` already holds the page `<h1>`. Heading order on the page is h1, h2, h3.
- **Header vs tab counts:** the header counts Ready recordings only (FR-005); the Recordings tab chip counts
  every recording the tab lists, processing and failed ones included. Both follow the spec.
- **T027 (responsive):** checked in the running app with a Student. At 1280 x 800 with a 600-character
  description, the title ends at 172 px, the counts at 204 px, About this course at 454 px and Up next at
  552 px, all above the fold (SC-001). At 768 and 375 px the columns stack with the main column first, the
  page never scrolls sideways, and at 375 px the tab list scrolls sideways (511 px of tabs in 293 px). A long
  course title wraps. Fix made: the material row's shortened name and file name now carry a `title` with the
  full text (FR-015). Join session being one click is covered by the UpNextCard tests; no session was Live.
- **T028 (accessibility):** Lighthouse itself was not run, because the in-app browser has no dev tools and
  neither Lighthouse nor axe-core is installed. The same checks were scripted in the page on all four tabs:
  every control has a name, no image lacks `alt`, no id repeats, every ARIA reference resolves, the tab
  roles are wired, every text passes WCAG AA contrast, and every Tab stop shows a focus ring. Fix made:
  only the selected tab carries `aria-controls`, since only its panel is mounted (a dangling reference fails
  Lighthouse's ARIA check). To do: run Lighthouse once in Chrome dev tools to confirm SC-007.
- **T029:** every new key is in en, ro and ru with the plural forms each language needs; no NBSP added.
- **T030:** `npm run lint`, `npm run build` and `npm test` (531 tests) pass. Backend: format, build, unit
  (2286) and architecture (26) tests pass. The running API locks its output, so build and tests ran with
  `--artifacts-path` set to an ignored folder inside the repo, removed afterwards.
- **T031 (quickstart):**
  - S1: pass for the enrolled Student (two columns) and the Teacher (management view with banner). Courses
    without an Active enrollment show the plain view with the banner. The Admin was not checked.
  - S2: header and counts pass; "No session is planned yet" passes. S2.2 and S2.3 (a Scheduled session, then
    Live with Join) were not run, since they need the Teacher to schedule and start a session; the UpNextCard
    tests cover both.
  - S3: pass. `?tab=materials|recordings|faq` select their tab, `sessions` and `bogus` open Overview, the tab
    list is in view, a reload keeps the tab, and ArrowRight, ArrowLeft, Home and End move between tabs.
  - S4: "Watch latest recording" links to the newest Ready recording and skips the failed one; Download names
    the newest material with type and size. The download itself and the hidden-card case are covered by the
    QuickAccessCard tests, not run by hand.
  - S5: S5.2 passes (see T027). S5.1 (blocking a request) and S5.3 are covered by the component tests.
  - S6: Romanian and Russian are complete and the plurals are right ("5 занятий · 1 материал · 2 записи").
    Fix made: the Russian "Active enrollment" now reads "Вы записаны на курс", because "запись" also means
    "recording" on the same card. Keyboard pass as in T028.
