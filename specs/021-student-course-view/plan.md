# Implementation Plan: Enrolled Student Course View

**Branch**: `021-student-course-view` | **Date**: 2026-12-08 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/021-student-course-view/spec.md`

## Summary

A Student with an Active enrollment who opens `/courses/:id` gets the workspace from
[`specs/design/student_enrolledcourse_view.html`](../design/student_enrolledcourse_view.html), drawn in the
app's existing look (FR-018):

- **Header**: back link, an Enrolled badge, the title, the course status, and the counts of sessions, materials
  and ready recordings.
- **Main column**: an "About this course" card, and a tab card with Overview (sessions), Materials, Recordings
  and FAQ.
- **Side column**: the cover with "Active enrollment", an "Up next" card, and a "Quick access" card.

Everyone else keeps today's page: owners and Admins the management view, everyone without an Active enrollment
today's read-only view.

**Technical approach**: frontend only. The page reads the queries the student view already uses (sessions,
enrollment, materials, recordings, FAQ), so no endpoint, DTO or migration changes. The decisions are:

- **The switch**: `CourseStudentView` waits for the enrollment and renders the new `EnrolledCourseView` for an
  Active one (research R1). The cover moves from `CoursePage` into each view (R6).
- **Tabs**: a small hook keeps the tab in `?tab=`, with the same keyboard model as the management view, which
  itself is not changed (R2). `?tab=sessions` from notifications opens Overview (R3).
- **Derived values**: "Up next", the counts and Quick access are pure functions of the loaded data (R4, R5),
  unit-tested on their own.
- **Content**: the existing Materials, Recordings and FAQ sections are reused inside the tabs with an `asTab`
  option, as `RecordingsSection` already has (R7).

## Technical Context

**Language/Version**: TypeScript 6 (frontend only)

**Primary Dependencies**: React 19, TanStack Query 5, React Router 7, i18next, Tailwind CSS, lucide-react
icons. No new packages.

**Storage**: none (no new or changed data)

**Testing**: Vitest + Testing Library (frontend). No backend test changes.

**Target Platform**: browser SPA

**Project Type**: Web application (React SPA on the existing API)

**Layers touched**: Web only. Domain, Application, Infrastructure and Api are unchanged.

**Schema change**: No

**Performance Goals**: no extra requests compared with today's enrolled view: the same five queries, which run
in parallel (R8).

**Constraints**:

- Only Students with an Active enrollment see the new design (FR-001, FR-002, SC-005).
- No new access: everything shown is already returned to the enrolled Student today (FR-003).
- Existing `?tab=materials|recordings|faq|sessions` links keep working (FR-009, SC-004).
- The app's colors, fonts and icons; the design's layout (FR-018).

**Scale/Scope**: one page, about 9 new components and helpers, changes to 7 existing files (and 1 existing test)

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- [x] **I. Layers**: no backend change.
- [x] **II. Domain**: no entity changes.
- [x] **III. Use cases**: none added or changed.
- [x] **IV. Endpoints**: none added or changed. Authorization stays on the server: the materials,
  recordings, FAQ and classroom endpoints keep refusing anyone without an Active enrollment.
- [x] **V. Persistence**: no schema change, so no migration.
- [x] **VI. Tests**: Vitest for the derived values (Up next, counts, Quick access, tab parsing) and for the
  view (who sees it, tabs and keyboard, deep links, empty and error states per part).
- [x] **VII. Frontend**:
  - code stays in `features/courses` and the reused feature folders
  - data goes through the existing TanStack Query hooks and `api-client`
  - routes and guards are unchanged
  - new keys are added to en, ro and ru
- [x] **VIII. Realtime**: not touched. Session status is picked up as today (R5).
- [x] **Quality gates**: `npm run lint`, `npm run build` and `npm test` (frontend). The backend gates still
  run before finishing, and nothing there changes.

No violations, so Complexity Tracking is empty.

**Post-design re-check (after Phase 1)**: still passes. The only contract is the UI contract in
`contracts/ui.md`; no API contract changes.

## Project Structure

### Documentation (this feature)

```text
specs/021-student-course-view/
├── spec.md
├── plan.md              # this file
├── research.md          # R1–R8
├── data-model.md        # view model: derived values, no stored data
├── quickstart.md        # validation scenarios S1–S6
├── contracts/
│   └── ui.md            # layout, components, states, tab values, translation keys
├── checklists/requirements.md
└── tasks.md             # /speckit-tasks, not created here
```

### Source Code (repository root)

```text
frontend/education-platform-web/src/
├── pages/CoursePage.tsx (+ existing test)                 # MODIFIED: cover only above the management view (R6)
├── features/courses/
│   ├── hooks/use-tab-param.ts (+ use-tab-param.test.tsx)   # NEW: ?tab= state + arrow/Home/End keys (R2)
│   ├── components/CourseStudentView.tsx (+ new test)       # MODIFIED: switch to EnrolledCourseView (R1); cover
│   ├── enrolled-course.ts (+ test)                         # NEW: upNext, counts, quickAccess, tab parsing (R3–R5)
│   └── components/enrolled/
│       ├── EnrolledCourseView.tsx (+ test)                 # NEW: header, two columns
│       ├── EnrolledCourseHeader.tsx                        # NEW: back link, badges, counts
│       ├── EnrolledCourseTabs.tsx (+ test)                 # NEW: Overview, Materials, Recordings, FAQ
│       ├── SessionsOverview.tsx                            # NEW: the session list (today's rows)
│       ├── UpNextCard.tsx (+ test)                         # NEW
│       ├── QuickAccessCard.tsx (+ test)                    # NEW
│       └── CourseSideCover.tsx                             # NEW: cover + "Active enrollment"
├── features/materials/components/MaterialsSection.tsx      # MODIFIED: asTab (no heading/id when in a tab)
├── features/faq/components/FaqSection.tsx                  # MODIFIED: asTab
└── i18n/locales/{en,ro,ru}/translation.json                # MODIFIED: courses.enrolled.* keys (contracts/ui.md)
```

**Structure Decision**:

- All work is Frontend-agent work in `frontend/education-platform-web/` (AGENTS.md). There is no API hand-off.
- The new view lives in `features/courses/components/enrolled/`, next to the two existing course views.
- The derived values live in one plain module, `enrolled-course.ts`, so they are tested without rendering.
- `CourseManagementView` is not changed. Moving its tab logic onto `use-tab-param` could follow later; it is
  left alone here because its tabs also guard unsaved changes.

## Complexity Tracking

No constitution violations.
