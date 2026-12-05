---

description: "Task list for 007 Course Management UI"
---

# Tasks: Course Management UI

**Input**: Design documents from `specs/007-course-management-ui/`

**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md),
[data-model.md](./data-model.md), [contracts/course-management-api.md](./contracts/course-management-api.md),
[quickstart.md](./quickstart.md)

**Tests**: Included. Constitution Principle VI asks for unit tests on the new query, validator and
endpoint. SC-003 says the Markdown rule is "tested", which is why the plan adds Vitest (research R11).
Frontend tests cover logic only (mapping, validation, action rules, time conversion, Markdown safety).

**Organization**: Tasks are grouped by user story. Story phases follow the spec's priorities: the three
P1 stories (US1, US2, US4) first, then the P2 stories (US3, US5). Story labels keep the spec's numbers.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on unfinished tasks)
- **[Story]**: The user story the task belongs to (US1–US5)
- `web/` below is short for `frontend/education-platform-web/`; every task still names the full path.

## Commands

```powershell
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj
dotnet format EducationPlatform.slnx --verify-no-changes
# frontend (from frontend/education-platform-web)
npm run lint
npm run build
npm run test
```

---

## Phase 1: Setup

**Purpose**: A green baseline and the frontend test runner.

- [X] T001 Confirm the baseline is green: `dotnet build EducationPlatform.slnx`, the unit and architecture tests, and `npm run lint` and `npm run build` in frontend/education-platform-web.
- [X] T002 Add the frontend test runner (research R11, plan Complexity Tracking):
  - dev dependencies `vitest`, `@testing-library/react`, `@testing-library/jest-dom` and `jsdom`, and a `"test": "vitest run"` script, in frontend/education-platform-web/package.json
  - a `test` block (`environment: 'jsdom'`, `setupFiles: ['./src/test/setup.ts']`) in frontend/education-platform-web/vite.config.ts
  - frontend/education-platform-web/src/test/setup.ts, which imports `@testing-library/jest-dom/vitest`
  - make sure `npm run lint` and `npm run build` ignore or type-check the test files without errors
- [X] T003 Run `npm run test` once with an empty suite to confirm the runner starts.

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared UI, time and error helpers, the course and session API calls, and the action rules
that every story uses.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete.

### Tests for the foundation

- [X] T004 [P] Test `MarkdownContent` in frontend/education-platform-web/src/components/ui/MarkdownContent.test.tsx (SC-003): `<script>alert(1)</script>`, `<img src=x onerror=alert(1)>` and raw `<div>` render as text and create no element of that tag; a `javascript:` link has no `href`; an `https:` link opens in a new tab with `rel="noopener noreferrer"`.
- [X] T005 [P] Test the time helpers in frontend/education-platform-web/src/lib/date-time.test.ts: a `datetime-local` value converts to the right UTC ISO string and back, using a fixed `TZ` (for example `process.env.TZ = 'Europe/Chisinau'` in the test setup) (research R7).
- [X] T006 [P] Test `getProblemMessageKey` in frontend/education-platform-web/src/lib/problem-messages.test.ts: every server text in the contract's "Known texts" table maps to its key, and each status fallback (400, 403, 404, 409, 429, 500, network error) maps to its key (research R3, SC-002).
- [X] T007 [P] Test `getCourseActions` in frontend/education-platform-web/src/features/courses/course-actions.test.ts: every row of the data-model.md "Course actions" table, for owner, Admin and a non-owner Teacher.

### Implementation for the foundation

- [X] T008 [P] Create frontend/education-platform-web/src/lib/date-time.ts (research R7): move `formatSessionTime` and `formatTimeOfDay` from frontend/education-platform-web/src/features/catalog/format.ts, and add `toUtcIso(localValue)` and `toLocalInputValue(iso)`. Make catalog/format.ts re-export from the new file so the catalog keeps working. Must make T005 pass.
- [X] T009 [P] Create frontend/education-platform-web/src/lib/problem-messages.ts (research R3): `type ProblemAction = 'createCourse' | 'updateCourse' | 'publishCourse' | 'unpublishCourse' | 'archiveCourse' | 'restoreCourse' | 'deleteCourse' | 'planSession' | 'updateSession' | 'rescheduleSession' | 'cancelSession' | 'startSession' | 'completeSession' | 'removeStudent' | 'liftBlock' | 'listTeachers'` and `getProblemMessageKey(action, error): string`, following the contract's "Error messages" section exactly. It reads `detail`, then `title`, from `ApiError.responseBody`. Must make T006 pass.
- [X] T010 [P] Create `ToastProvider` and `useToast()` in frontend/education-platform-web/src/components/ui/Toast.tsx (research R5): a `role="status"` `aria-live="polite"` region, at most 3 toasts, closed after 5 seconds or on click. Wrap the app in it in frontend/education-platform-web/src/main.tsx.
- [X] T011 [P] Create `ConfirmDialog` in frontend/education-platform-web/src/components/ui/ConfirmDialog.tsx (research R6): native `<dialog>` with `showModal()`, props `open`, `title`, `message`, `confirmLabel`, `destructive`, `pending`, `onConfirm`, `onCancel`, and `children` for an extra field. Escape and Cancel close it; the confirm button is disabled while `pending`.
- [X] T012 [P] Create `CharacterCounter` in frontend/education-platform-web/src/components/ui/CharacterCounter.tsx (`length / limit`, red and announced with `aria-live` past the limit) and `MarkdownEditor` in frontend/education-platform-web/src/components/ui/MarkdownEditor.tsx (research R4): a labelled `<textarea>` with Write and Preview tabs; Preview uses `MarkdownContent`; the counter counts the source exactly as typed.
- [X] T013 [P] Create `StatusBadge` in frontend/education-platform-web/src/components/ui/StatusBadge.tsx for course statuses (Draft, Published, Archived) and session statuses (Scheduled, Live, Completed, Cancelled), with translated labels.
- [X] T014 [P] Create `getCourseActions(course, viewer)` in frontend/education-platform-web/src/features/courses/course-actions.ts, per the data-model.md "Course actions" table (research R14). `viewer` is `{ id, isAdmin }`; `canManage` is `isAdmin || course.teacherId === viewer.id` (research R10). Export `canManageCourse` too. Must make T007 pass.
- [X] T015 Add the course command calls to frontend/education-platform-web/src/features/courses/api/courses-api.ts and their request types to frontend/education-platform-web/src/features/courses/types.ts, per the contract's Courses table: `createCourse`, `updateCourse`, `publishCourse`, `unpublishCourse`, `archiveCourse`, `restoreCourse`, `deleteCourse`.
- [X] T016 Let `apiClient.delete` take an optional body in frontend/education-platform-web/src/lib/api-client.ts (`delete: <T>(path: string, body?: unknown)`), because cancelling a session sends `{ reason }` in the DELETE body (contract, Sessions).
- [X] T017 [P] Create the read side of the new feature folder frontend/education-platform-web/src/features/course-sessions/: `types.ts` (`CourseSession`, `CourseSessionStatus`, per the contract's Sessions table), `api/course-sessions-api.ts` (`getCourseSessions`), and `hooks/use-course-sessions.ts` with `courseSessionsQueryKeys` (`all`, `list(courseId)`) and `useCourseSessions(courseId)` (research R12).
- [X] T018 Add the shared translation keys to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json: `errors.*` (validation, notOwner, notFound, tooManyRequests), `common.confirm`, `common.cancel`, `common.save`, `common.saving`, the status badge labels, and the Markdown editor labels (write, preview, counter).

**Checkpoint**: `npm run lint`, `npm run build` and `npm run test` pass. User story work can begin.

---

## Phase 3: User Story 1 - Create a course (Priority: P1) 🎯 MVP

**Goal**: A Teacher creates a Draft course from `/courses/new`; an Admin does the same and picks the
teacher.

**Independent Test**: As a Teacher, create a course from `/courses/new` and see it first in `/courses`
with a Draft badge and a "Course created" toast (quickstart §4, §5).

### Tests for User Story 1

- [X] T019 [P] [US1] Handler tests in tests/EducationPlatform.UnitTests/Application/Identity/ListTeachersQueryHandlerTests.cs: an Admin gets the page with `TeacherOption` items built from the users `IIdentityService.ListAsync` returns, and `ListAsync` is called with role `Teacher`, active only, and the trimmed search; a non-Admin gets `ListTeachersError.Forbidden` and `ListAsync` is not called.
- [X] T020 [P] [US1] Validator tests in tests/EducationPlatform.UnitTests/Application/Identity/ListTeachersQueryValidatorTests.cs for data-model.md `ListTeachersQuery.Search`, `ListTeachersQuery.PageNumber` and `ListTeachersQuery.PageSize` (valid and boundary values on each side).
- [X] T021 [P] [US1] Endpoint tests in tests/EducationPlatform.UnitTests/Api/Endpoints/Users/ListTeachersEndpointTests.cs: 200 with the contract shape, where each item serializes to exactly `id` and `displayName` (data-model.md `TeacherOption.Id`, `TeacherOption.DisplayName`); `Forbidden` → 403; an unknown error value throws `InvalidOperationException`.
- [X] T022 [P] [US1] Integration test in tests/EducationPlatform.IntegrationTests/Identity/ListTeachersTests.cs against PostgreSQL: with an active Teacher, an inactive Teacher, a Student and an Admin seeded, only the active Teacher is listed; the search narrows the result.
- [X] T023 [P] [US1] Test `validateCourseForm` in frontend/education-platform-web/src/features/courses/course-validation.test.ts: data-model.md `CourseFormValues.title` (empty, spaces only, 200 and 201 characters after trimming), `CourseFormValues.description` (4000 and 4001 characters of source), and `CourseFormValues.teacherId` (required only in Admin create mode).

### Implementation for User Story 1

- [X] T024 [P] [US1] Create `TeacherOption` in src/EducationPlatform.Application/Identity/DTO/TeacherOption.cs (data-model.md `TeacherOption.Id`, `TeacherOption.DisplayName`).
- [X] T025 [P] [US1] Create `ListTeachersQuery`, `ListTeachersResult` (items, page number, page size, total count, total pages) and `ListTeachersError { Forbidden }` in src/EducationPlatform.Application/Identity/UseCases/Queries/ListTeachers/, following `ListUsers` next to it.
- [X] T026 [P] [US1] Create `ListTeachersQueryValidator` in src/EducationPlatform.Application/Identity/UseCases/Queries/ListTeachers/ListTeachersQueryValidator.cs for data-model.md `ListTeachersQuery.Search`, `ListTeachersQuery.PageNumber` and `ListTeachersQuery.PageSize`. Must make T020 pass.
- [X] T027 [US1] Implement `ListTeachersQueryHandler` in src/EducationPlatform.Application/Identity/UseCases/Queries/ListTeachers/ListTeachersQueryHandler.cs (research R2): check the Admin role with `ICurrentUser`, call `IIdentityService.ListAsync(new UserListFilter(search, IdentityRules.TeacherRole, true, page, pageSize))`, and map each user to `TeacherOption` (depends on T024, T025). Must make T019 pass.
- [X] T028 [P] [US1] Create `ListTeachersRequest` (`Search`, `Page` = 1, `PageSize` = 20) and `TeacherListResponse` (`Items` of `TeacherOptionResponse(Id, DisplayName)`, `TotalCount`, `PageNumber`, `PageSize`, `TotalPages`) in src/EducationPlatform.Api/Endpoints/Users/DTO/.
- [X] T029 [US1] Create `ListTeachersEndpoint` in src/EducationPlatform.Api/Endpoints/Users/ListTeachersEndpoint.cs: `Get("/api/users/teachers")`, `Policies("AdminOnly")`, `Forbidden` → 403, any other error → `InvalidOperationException`. Confirm the route doesn't clash with `/api/users/{id:guid}` and `/api/users/me`. Then tell Frontend that the contract is ready, per AGENTS.md (depends on T027, T028). Must make T021 and T022 pass.
- [X] T030 [P] [US1] Create the new feature folder frontend/education-platform-web/src/features/users/: `types.ts` (`TeacherOption`, `TeacherListResponse` per the contract), `api/users-api.ts` (`listTeachers({ search, page, pageSize })`), and `hooks/use-teachers.ts` with `usersQueryKeys.teachers(params)` and `useTeachers(search, enabled)`.
- [X] T031 [P] [US1] Create `validateCourseForm(values, mode)` in frontend/education-platform-web/src/features/courses/course-validation.ts for data-model.md `CourseFormValues.title`, `CourseFormValues.description` and `CourseFormValues.teacherId`. It returns a translation key per field. Must make T023 pass.
- [X] T032 [US1] Create frontend/education-platform-web/src/features/courses/hooks/use-course-mutations.ts with `useCreateCourse()`. On success it invalidates `coursesQueryKeys.all` and `catalogQueryKeys.all` (research R12).
- [X] T033 [US1] Create `TeacherPicker` in frontend/education-platform-web/src/features/courses/components/TeacherPicker.tsx (research R15): a labelled search box with a 300 ms debounce, a result list of display names (20 per page), the selected teacher shown, keyboard-selectable, and the required-field message.
- [X] T034 [US1] Create `CourseForm` in frontend/education-platform-web/src/features/courses/components/CourseForm.tsx with modes `create` and `edit`: title input with `CharacterCounter`, `MarkdownEditor` for the description, `TeacherPicker` only in Admin create mode, client validation from T031 before sending, an `onDirtyChange` callback, and a form-level error area for the translated server message (research R3). The input is kept on any error (US1 scenario 5).
- [X] T035 [US1] Create `CreateCoursePage` in frontend/education-platform-web/src/pages/CreateCoursePage.tsx: uses `CourseForm` in create mode; on success shows the "Course created" toast and navigates to `/courses` (FR-002); on failure shows `getProblemMessageKey('createCourse', error)`.
- [X] T036 [US1] Register `/courses/new` in frontend/education-platform-web/src/App.tsx inside `RoleProtectedRoute allowedRoles={['Admin', 'Teacher']}`, before `/courses/:id` so `new` isn't read as an ID.
- [X] T037 [US1] Update frontend/education-platform-web/src/pages/CoursesPage.tsx: a "New course" button for Teacher and Admin only (US1 scenario 1), and the list built from a new `CourseCard` in frontend/education-platform-web/src/features/courses/components/CourseCard.tsx with title, `StatusBadge` and a link to `/courses/:id`. The API already lists newest first, so the new Draft is the first card.
- [X] T038 [P] [US1] Add the `courses.create.*` keys (page title, button, form labels, the teacher picker labels and messages, validation messages, "Course created") to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json.

**Checkpoint**: US1 works on its own (quickstart §4, §5).

---

## Phase 4: User Story 2 - Edit details and change status (Priority: P1)

**Goal**: The owner or an Admin opens `/courses/:id`, edits the details, and publishes, unpublishes,
archives or (Admin) restores the course. Everyone else gets the student view.

**Independent Test**: As the owner, edit a Draft's title, publish it, and see the badge and offered
actions change (quickstart §6).

### Implementation for User Story 2

- [X] T039 [US2] Add `useUpdateCourse`, `usePublishCourse`, `useUnpublishCourse`, `useArchiveCourse` and `useRestoreCourse` to frontend/education-platform-web/src/features/courses/hooks/use-course-mutations.ts. Each invalidates `coursesQueryKeys.all` and `catalogQueryKeys.all` on success; on a 409 or 403 it also refetches `coursesQueryKeys.detail(id)` (research R12, Edge Cases).
- [X] T040 [US2] Create `CourseStudentView` in frontend/education-platform-web/src/features/courses/components/CourseStudentView.tsx: title, `MarkdownContent` description, and the course's sessions from `useCourseSessions` in local time (read-only). Move what is still useful from frontend/education-platform-web/src/pages/CourseDetailsPage.tsx into it.
- [X] T041 [US2] Create `CourseManagementView` in frontend/education-platform-web/src/features/courses/components/CourseManagementView.tsx (research R1, R8, R9):
  - header with title, `StatusBadge` and `CourseStatusActions` (T043)
  - tabs built from one table (`details`, `sessions`, `students`), with the active tab in `?tab=` and `details` as the default; Invitations, Materials and FAQ are not in the table yet
  - accessible tabs (`role="tablist"`, `aria-selected`, arrow keys)
  - when the active tab reports unsaved changes, switching tabs opens `ConfirmDialog` ("Discard your changes?"), and a `beforeunload` listener warns on reload or close
  - Sessions and Students start as empty panels that US4 and US5 fill in
- [X] T042 [US2] Create `CourseDetailsTab` in frontend/education-platform-web/src/features/courses/components/CourseDetailsTab.tsx: `CourseForm` in edit mode with the current values; on save a "Changes saved" toast and the new values shown (US2 scenario 2); read-only (plain `MarkdownContent`, no form) when the course is Archived (US2 scenario 5).
- [X] T043 [US2] Create `CourseStatusActions` in frontend/education-platform-web/src/features/courses/components/CourseStatusActions.tsx: buttons from `getCourseActions` (Publish, Unpublish, Archive, Restore), each behind `ConfirmDialog` (FR-006); errors through `getProblemMessageKey`, so archiving with a Live session shows "End the live session first" (US2 scenario 4); a 403 shows "You no longer own this course".
- [X] T044 [US2] Create `CoursePage` in frontend/education-platform-web/src/pages/CoursePage.tsx (research R9, R10): loads the course and the current user, shows a skeleton while loading, a translated 404 and error state, and then `CourseManagementView` when `canManageCourse` is true, otherwise `CourseStudentView`. Point `/courses/:id` at it in frontend/education-platform-web/src/App.tsx and delete frontend/education-platform-web/src/pages/CourseDetailsPage.tsx.
- [X] T045 [P] [US2] Add the `courses.manage.*` keys (tab names, status action labels, confirmation titles and messages, "Changes saved", "Discard your changes?", the read-only note, "Restore to Draft") and the `courses.errors.*` keys for update, publish, unpublish, archive and restore from the contract table to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json.

**Checkpoint**: US1 and US2 work together (quickstart §6).

---

## Phase 5: User Story 4 - Manage sessions (Priority: P1)

**Goal**: The owner plans, edits, reschedules, cancels, starts and completes sessions in the Sessions tab.

**Independent Test**: Plan a session in local time, see it in UTC in the API, and reschedule it with a
reason (quickstart §8).

### Tests for User Story 4

- [X] T046 [P] [US4] Test `getSessionActions` in frontend/education-platform-web/src/features/course-sessions/session-actions.test.ts: each row of the data-model.md "Session actions" table, the start-window edges (15 minutes before the start, and the end), and no actions on an Archived course.
- [X] T047 [P] [US4] Test `validateSessionForm` and `validateChangeReason` in frontend/education-platform-web/src/features/course-sessions/session-validation.test.ts: data-model.md `SessionFormValues.title`, `SessionFormValues.description`, `SessionFormValues.startsAtLocal` (past value rejected, using a fixed "now"), `SessionFormValues.endsAtLocal` (equal to the start rejected) and `ChangeReason.reason` (empty, 500 and 501 characters after trimming).

### Implementation for User Story 4

- [X] T048 [P] [US4] Create `getSessionActions(session, courseStatus, now)` in frontend/education-platform-web/src/features/course-sessions/session-actions.ts per the data-model.md "Session actions" table, with `START_WINDOW_LEAD_MINUTES = 15` mirroring `CourseSession.StartWindowLead` (research R13). Must make T046 pass.
- [X] T049 [P] [US4] Create `validateSessionForm(values, now)` and `validateChangeReason(reason)` in frontend/education-platform-web/src/features/course-sessions/session-validation.ts for data-model.md `SessionFormValues.title`, `SessionFormValues.description`, `SessionFormValues.startsAtLocal`, `SessionFormValues.endsAtLocal` and `ChangeReason.reason`. Must make T047 pass.
- [X] T050 [US4] Add `createSession`, `updateSessionDetails`, `rescheduleSession`, `cancelSession` (DELETE with `{ reason }`, using T016), `startSession` and `completeSession` to frontend/education-platform-web/src/features/course-sessions/api/course-sessions-api.ts, with request types in types.ts, per the contract's Sessions table. Times go out through `toUtcIso` (FR-008).
- [X] T051 [US4] Create frontend/education-platform-web/src/features/course-sessions/hooks/use-course-session-mutations.ts with one mutation per call in T050. Each invalidates `courseSessionsQueryKeys.list(courseId)` and `catalogQueryKeys.all`; a 409 also refetches the course (research R12).
- [X] T052 [US4] Create `SessionForm` in frontend/education-platform-web/src/features/course-sessions/components/SessionForm.tsx with modes `plan` (title, `MarkdownEditor` description, local start and end via `datetime-local`, the note that enrolled students are notified, 003 FR-015) and `edit` (title and description only). It validates with T049 and shows the server error inline, keeping the input (US4 scenario 3).
- [X] T053 [US4] Create `RescheduleSessionDialog` and `CancelSessionDialog` in frontend/education-platform-web/src/features/course-sessions/components/ on top of `ConfirmDialog`, each with the required reason field and counter (data-model.md `ChangeReason.reason`); reschedule also has local start and end.
  - Built as one `SessionChangeDialog` with a `kind` of `reschedule` or `cancel`, because the two dialogs differ only in their texts and the time fields.
- [X] T054 [US4] Create `SessionsTab` in frontend/education-platform-web/src/features/course-sessions/components/SessionsTab.tsx: "Plan a session" opens `SessionForm`; the list shows each session's title, local start–end with the time zone, `StatusBadge`, and the actions from `getSessionActions` (Edit, Reschedule, Cancel, Start, Complete), Start and Complete behind `ConfirmDialog`; the empty state "No sessions planned yet"; it reports unsaved changes to the parent. Plug it into `CourseManagementView`.
- [X] T055 [P] [US4] Add the `sessions.*` keys (form labels, notification note, actions, dialogs, empty state, validation messages, and the `sessions.errors.*` keys from the contract table) to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json.

**Checkpoint**: All P1 stories work (quickstart §5, §6, §8).

---

## Phase 6: User Story 3 - Delete a Draft (Priority: P2)

**Goal**: The owner or an Admin deletes a Draft with no content.

**Independent Test**: Delete a new Draft from its card; try a Draft with a session and see "archive it
instead" (quickstart §7).

### Implementation for User Story 3

- [X] T056 [US3] Add `useDeleteCourse()` to frontend/education-platform-web/src/features/courses/hooks/use-course-mutations.ts. On success it removes `coursesQueryKeys.detail(id)` and invalidates the course lists.
- [X] T057 [US3] Add Delete to `CourseCard` (frontend/education-platform-web/src/features/courses/components/CourseCard.tsx) and to `CourseStatusActions`, offered only when `getCourseActions` includes it (Draft and `canManage`, FR-007). Both go through `ConfirmDialog` with `destructive`. The 409 shows `courses.errors.deleteHasContent` ("This course has content. Archive it instead.") or `courses.errors.deleteNotDraft`. Deleting from the management page returns to `/courses` with a toast.
- [X] T058 [P] [US3] Add the delete keys (button, confirmation, toast, both 409 messages) to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json.

**Checkpoint**: US3 works (quickstart §7).

---

## Phase 7: User Story 5 - Students tab (Priority: P2)

**Goal**: The owner sees the roster, removes a student and lifts a block. The Invitations tab waits for
008 (research R1).

**Independent Test**: Remove a student from the Students tab and see their status change to Removed
(quickstart §9).

### Implementation for User Story 5

- [X] T059 [P] [US5] Add the roster types (`RosterEntry` with data-model.md `RosterEntry.studentId`, `RosterEntry.displayName`, `RosterEntry.email`, `RosterEntry.status`, `RosterEntry.enrolledAt`, `RosterEntry.withdrawnAt`, `RosterEntry.isBlocked`; and the paged response) to frontend/education-platform-web/src/features/enrollments/types.ts, and `getCourseRoster`, `removeStudent` and `liftEnrollmentBlock` to frontend/education-platform-web/src/features/enrollments/api/enrollments-api.ts, per the contract's Roster table.
- [X] T060 [US5] Create frontend/education-platform-web/src/features/enrollments/hooks/use-course-roster.ts (`enrollmentsQueryKeys.roster(courseId, page)` added to the existing key factory) and frontend/education-platform-web/src/features/enrollments/hooks/use-roster-mutations.ts (`useRemoveStudent`, `useLiftEnrollmentBlock`), which invalidate the roster on success.
  - Built as one `useRosterCommand(courseId)` taking `{ kind: 'remove' | 'liftBlock', studentId }`; the roster badge derives Removed from `Withdrawn` plus `isBlocked` (`rosterDisplayStatus`).
- [X] T061 [US5] Create `StudentsTab` in frontend/education-platform-web/src/features/enrollments/components/StudentsTab.tsx: a paged table with an initials avatar and display name, the email column only when `RosterEntry.email` is present (Admins), a status badge for `RosterEntry.status`, enrolled and withdrawn dates in local time, and the actions from the data-model.md "Roster actions" table (Remove for Active; Lift block when `RosterEntry.isBlocked`), both behind `ConfirmDialog`; no actions on an Archived course; the empty state "No students yet"; errors through `getProblemMessageKey`. Plug it into `CourseManagementView`.
- [X] T062 [P] [US5] Add the `roster.*` keys (columns, statuses, actions, confirmations, empty state, and the `roster.errors.*` keys from the contract table) to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json.

**Checkpoint**: All stories work (quickstart §4–§9).

---

## Phase 8: Polish & Cross-Cutting Concerns

- [X] T063 `dotnet format EducationPlatform.slnx --verify-no-changes`, and check CRLF line endings on the new C# files (.editorconfig).
- [X] T064 Run `dotnet build EducationPlatform.slnx`, the unit tests, the architecture tests and the integration tests (tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj).
- [X] T065 [P] Run `npm run lint`, `npm run build` and `npm run test` in frontend/education-platform-web.
- [X] T066 [P] Check that every translation key used in frontend/education-platform-web/src exists in all three of frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json, including plural forms for ro and ru (FR-009).
- [ ] T067 Run quickstart §4–§12 in specs/007-course-management-ui/quickstart.md against the running stack, including the edge cases (§10), the `<script>` check and the ro and ru pass (§11), and the SC-001 timing (§12).
- [X] T068 Update specs/007-course-management-ui/spec.md:
  - Status: Implemented
  - a Known Gaps section: Invitations, Materials and FAQ tabs wait for 008 and 012 (research R1); "Open classroom" waits for 004's frontend and a classroom ID in the sessions list (R13); in-app navigation away from a dirty form isn't guarded (R8); the roster doesn't link to student profiles until 014; no avatar images; error mapping relies on server text until ProblemDetails get stable codes (R3)
  - and in specs/001-course-management/spec.md (Gap 8) and specs/003-course-sessions/spec.md (Gap 11), note that the frontend was built in 007, with what is still missing.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: no dependencies.
- **Foundational (Phase 2)**: depends on Setup (T002 for the test files). It blocks all stories.
- **US1 (Phase 3)**: depends on Foundational. Its backend tasks (T019–T029) need nothing from the
  frontend and can start right after Setup.
- **US2 (Phase 4)**: depends on Foundational and on US1's `CourseForm` (T034) and `use-course-mutations.ts`
  (T032).
- **US4 (Phase 5)**: depends on US2's `CourseManagementView` (T041), where the tab is plugged in.
- **US3 (Phase 6)**: depends on US1's `CourseCard` (T037) and US2's `CourseStatusActions` (T043).
- **US5 (Phase 7)**: depends on US2's `CourseManagementView` (T041).
- **Polish (Phase 8)**: depends on all stories.

### Story completion order

```text
Setup → Foundational → US1 → US2 ─┬─▶ US4
                                  ├─▶ US3
                                  └─▶ US5
                                        └─▶ Polish
```

US4, US3 and US5 are independent of each other once US2 is done.

### Within each story

- Tests before the code they cover (each implementation task names the test it must make pass).
- Backend: DTO and query types → validator → handler → endpoint.
- Frontend: types and API → hooks → components → page and route → translations.
- `use-course-mutations.ts` is edited by T032, T039 and T056 in that order; `CourseManagementView.tsx` by
  T041, T054 and T061; `App.tsx` by T036 and T044. Tasks on the same file never run in parallel.

## Parallel Examples

### Foundational

```text
T004, T005, T006, T007   (four test files)
T008, T009, T010, T011, T012, T013, T014, T017   (separate new files)
```

### User Story 1

```text
Backend:  T019, T020, T021, T022 (tests), then T024, T025, T026, T028 together
Frontend: T023, T030, T031, T038 together, while the backend is built
```

### User Story 4

```text
T046, T047 (tests), then T048, T049, T055 together
```

### After US2

```text
US4 (T046–T055), US3 (T056–T058) and US5 (T059–T062) can be worked on by different people.
US3 and US4 don't share files; US5 touches CourseManagementView.tsx only in T061.
```

## Implementation Strategy

### MVP first

1. Phase 1 and Phase 2.
2. Phase 3 (US1): teachers can create courses from the UI.
3. Stop and validate with quickstart §4 and §5.

### Incremental delivery

1. MVP (US1).
2. US2: courses can be edited and published, so they reach the catalog (006).
3. US4: the first session UI (003 Gap 11). With this, SC-001 can be measured.
4. US3 and US5.
5. Polish, then the quickstart run.

### Agent hand-off (AGENTS.md)

- Backend owns T019–T029 and finishes T029 (the contract is ready) before Frontend relies on
  `GET /api/users/teachers` in T030 and T033.
- Frontend owns every task under frontend/education-platform-web/, including the new dev dependencies
  (T002).
