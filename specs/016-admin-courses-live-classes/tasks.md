# Tasks: Admin Navigation, Live Classes and One Courses View

**Input**: Design documents from `/specs/016-admin-courses-live-classes/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md

**Tests**: Included. The constitution (VI) expects unit tests for new handlers, validators and endpoints,
and plan.md R14 lists the frontend tests.

**Organization**: One phase per user story, in spec priority order (US1 P1, US2 P1, US3 P2, US4 P2).

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependency on an unfinished task)
- **[Story]**: The user story the task belongs to (US1–US4)

## Path Conventions

- Backend: `src/EducationPlatform.{Application,Infrastructure,Api}/`, tests in `tests/EducationPlatform.UnitTests/`
- Frontend: `frontend/education-platform-web/src/` (written `web/` below)
- New .cs files: run `dotnet format whitespace EducationPlatform.slnx` after creating them (CRLF)
- Frontend style: 4-space indent, no semicolons, single quotes

## Commands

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

---

## Phase 1: Setup

**Purpose**: Confirm the baseline. No new dependencies (plan.md: `livekit-client` is already installed).

- [X] T001 Start the compose services and confirm the baseline is green: `dotnet build EducationPlatform.slnx`, unit tests, and `npm run lint`, `npm run build`, `npm test` in `frontend/education-platform-web`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: The role-aware navigation filter that US1 (Courses label, no "Browse courses") and US4 (no
"Students") both need (research R8, contracts/admin-ui.md "Navigation").

- [X] T002 Add `excludedRoles?: UserRole[]` and `labelKeyByRole?: Partial<Record<UserRole, string>>` to `NavigationItem` in web/components/layout/navigation.ts (no entries changed yet)
- [X] T003 Create `getVisibleNavigationItems(roles)` and `getNavigationLabelKey(item, roles)` in web/components/layout/visible-navigation.ts: an item shows when the user has an allowed role and none of its `excludedRoles`; the Admin label wins when the user has the Admin role (BR-003)
- [X] T004 [P] Tests for T003 (Admin, Teacher, Student, Admin+Teacher, excluded item, role label) in web/components/layout/visible-navigation.test.ts
- [X] T005 Use T003 in web/components/layout/AppSidebar.tsx for both the filter and each item's label

**Checkpoint**: The menu works as before for every role; the new fields are in place but unused.

---

## Phase 3: User Story 1 - Admin sees one Courses list with every course (Priority: P1) 🎯 MVP

**Goal**: Admins get one "Courses" list of every course with title search and status and teacher filters,
the teacher's name on each course, and no "Browse courses".

**Independent Test**: quickstart.md S2 (and S1 step 1 for the menu).

### Tests for User Story 1

- [X] T006 [P] [US1] Validator tests for the new filter rules (search over 200 characters, unknown status, empty-GUID teacher, valid combinations) in tests/EducationPlatform.UnitTests/Application/Courses/GetCoursesQueryValidatorTests.cs
- [X] T007 [P] [US1] Handler tests: the filter is passed through for Admin, Teacher and Student, and the role scope still applies, in tests/EducationPlatform.UnitTests/Application/Courses/GetCoursesQueryHandlerTests.cs
- [X] T008 [P] [US1] Tests for `LikePatterns.Escape` (`%`, `_`, `\`, mixed, empty) in tests/EducationPlatform.UnitTests/Infrastructure/Persistence/LikePatternsTests.cs
- [X] T009 [P] [US1] Endpoint tests: filters parsed and sent, `status=Bogus` → 400, `teacherDisplayName` in the response, in tests/EducationPlatform.UnitTests/Api/Endpoints/Courses/GetCoursesEndpointTests.cs

### Implementation for User Story 1 (backend)

- [X] T010 [P] [US1] Create the value object with `CourseListFilter.Search`, `CourseListFilter.Status` and `CourseListFilter.TeacherId` as defined in data-model.md, in src/EducationPlatform.Application/Courses/Models/CourseListFilter.cs
- [X] T011 [P] [US1] Create the read model with `CourseListItem.Course` and `CourseListItem.TeacherDisplayName` as defined in data-model.md, in src/EducationPlatform.Application/Courses/Models/CourseListItem.cs
- [X] T012 [US1] Add `Search`, `Status` and `TeacherId` to src/EducationPlatform.Application/Courses/UseCases/Queries/GetCourses/GetCoursesQuery.cs and change `GetCoursesResult` items to `CourseListItem` in GetCoursesResult.cs (depends on T010, T011)
- [X] T013 [US1] Add rules for data-model.md `CourseListFilter.Search` (trimmed length; the 200-character limit), `CourseListFilter.Status` (enum) and `CourseListFilter.TeacherId` (not empty) to src/EducationPlatform.Application/Courses/UseCases/Queries/GetCourses/GetCoursesQueryValidator.cs
- [X] T014 [US1] Change `GetPageAsync` to take a `CourseListFilter` and return `CourseListItem`s in src/EducationPlatform.Application/Courses/Interfaces/ICourseRepository.cs, and pass the filter from src/EducationPlatform.Application/Courses/UseCases/Queries/GetCourses/GetCoursesQueryHandler.cs (empty search becomes null)
- [X] T015 [P] [US1] Create `LikePatterns.Escape(string)` (escapes `\`, `%`, `_` with `\`) in src/EducationPlatform.Infrastructure/Persistence/LikePatterns.cs
- [X] T016 [US1] Implement the filter in src/EducationPlatform.Infrastructure/Persistence/Repositories/CourseRepository.cs: `EF.Functions.ILike(course.Title, "%" + LikePatterns.Escape(search) + "%", "\\")`, status and teacher conditions, count and page after filtering, and the teacher's display name joined from users in the same query (research R6)
- [X] T017 [US1] Add `Search`, `Status` (string) and `TeacherId` to src/EducationPlatform.Api/Endpoints/Courses/DTO/GetCoursesRequest.cs, `TeacherDisplayName` to src/EducationPlatform.Api/Endpoints/Courses/DTO/CourseListItemResponse.cs, and parse the status (case ignored, unknown → validation error 400) in src/EducationPlatform.Api/Endpoints/Courses/GetCoursesEndpoint.cs, following contracts/courses-list-api.md
- [X] T018 [US1] Fix every other caller of `ICourseRepository.GetPageAsync` and `GetCoursesResult` (search with Grep) so the solution builds, then run the backend tests

### Implementation for User Story 1 (frontend)

- [X] T019 [P] [US1] Add `search`, `status`, `teacherId` to the list params and `teacherDisplayName: string | null` to the list item in web/features/courses/types.ts and send the params in web/features/courses/api/courses-api.ts (only non-empty values)
- [X] T020 [P] [US1] Create `readCourseFilters(searchParams)` and `writeCourseFilters(filters, page)` (changing a filter drops `page`) in web/features/courses/course-filters.ts with tests in web/features/courses/course-filters.test.ts
- [X] T021 [US1] Include the filters in the query key and request in web/features/courses/hooks/use-courses.ts
- [X] T022 [US1] Create the filter bar (search box updating the address after 300 ms, status select, teacher combobox using `useTeachers`, "Unknown teacher" for an id it can't name) in web/features/courses/components/CourseFilters.tsx (research R7, contracts/admin-ui.md "Courses page")
- [X] T023 [US1] In web/pages/CoursesPage.tsx, for Admins: title "Courses", the filter bar, page number and filters read from and written to the address, and the "No course matches these filters" state with Clear filters
- [X] T024 [P] [US1] Show the teacher's display name (or "Unknown teacher") on each card in web/features/courses/components/CourseCard.tsx
- [X] T025 [US1] Set `labelKeyByRole: { Admin: 'navigation.allCourses' }` on Courses and `excludedRoles: ['Admin']` on Browse courses in web/components/layout/navigation.ts, and show the Admin title for `/courses` in web/components/layout/AppHeader.tsx
- [X] T026 [US1] Send a signed-in Admin from web/pages/CatalogPage.tsx to `/courses` and from web/pages/CatalogCoursePage.tsx to `/courses/:id` (`<Navigate replace>`); signed-out visitors and other roles see no change (FR-007, FR-008)
- [X] T027 [P] [US1] Add `navigation.allCourses`, `courses.filters.*`, `courses.noMatches`, `courses.clearFilters` and `courses.unknownTeacher` to web/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: quickstart.md S2 passes; Admins have one Courses list.

---

## Phase 4: User Story 2 - Admin sees and finishes every live session (Priority: P1)

**Goal**: The Live classes page lists every live session for Admins, with Finish behind a warning.

**Independent Test**: quickstart.md S3.

### Tests for User Story 2

- [X] T028 [P] [US2] Handler tests (Admin gets the page; non-Admin → `Forbidden`; empty) in tests/EducationPlatform.UnitTests/Application/CourseSessions/GetLiveCourseSessionsQueryHandlerTests.cs
- [X] T029 [P] [US2] Validator tests (page ≥ 1, pageSize 1–50) in tests/EducationPlatform.UnitTests/Application/CourseSessions/GetLiveCourseSessionsQueryValidatorTests.cs
- [X] T030 [P] [US2] Endpoint tests (200 with the contract fields, 403 mapping) in tests/EducationPlatform.UnitTests/Api/Endpoints/CourseSessions/GetLiveCourseSessionsEndpointTests.cs
- [X] T031 [P] [US2] Tests for the Finish outcome mapping (success, 404 and "cannot be completed" 409 → already ended, the same after this tab finished the session → ignored, concurrent-change 409 → problem message) in web/features/live-classes/finish-errors.test.ts

### Implementation for User Story 2 (backend)

- [X] T032 [P] [US2] Create the read model with `LiveCourseSession.SessionId`, `.CourseId`, `.CourseTitle`, `.SessionTitle`, `.TeacherId`, `.TeacherDisplayName`, `.ScheduledStartsAt`, `.ScheduledEndsAt`, `.StartedAt` and `.LiveClassroomId` as defined in data-model.md, in src/EducationPlatform.Application/CourseSessions/Models/LiveCourseSession.cs
- [X] T033 [US2] Add `GetLivePageAsync(int page, int pageSize, CancellationToken)` returning `(IReadOnlyList<LiveCourseSession> Items, int TotalCount)` to src/EducationPlatform.Application/CourseSessions/Interfaces/ICourseSessionRepository.cs (depends on T032)
- [X] T034 [US2] Implement it in src/EducationPlatform.Infrastructure/Persistence/Repositories/CourseSessionRepository.cs: sessions with status `Live` joined to their `Open` classroom, course and teacher; `StartedAt` from data-model.md `LiveCourseSession.StartedAt` (classroom `CreatedAt`, research R2); ordered by `StartedAt`, then session id
- [X] T035 [US2] Create `GetLiveCourseSessionsQuery`, `GetLiveCourseSessionsResult`, `GetLiveCourseSessionsError` (Forbidden), `GetLiveCourseSessionsQueryValidator` (page ≥ 1, pageSize 1–50, default 20) and `GetLiveCourseSessionsQueryHandler` (Admin role check through `ICurrentUser`) in src/EducationPlatform.Application/CourseSessions/UseCases/Queries/GetLiveCourseSessions/
- [X] T036 [US2] Create `GetLiveCourseSessionsRequest` and `GetLiveCourseSessionsResponse` in src/EducationPlatform.Api/Endpoints/CourseSessions/DTO/ and the endpoint `GET /api/course-sessions/live` with policy `AdminOnly` in src/EducationPlatform.Api/Endpoints/CourseSessions/GetLiveCourseSessionsEndpoint.cs, following contracts/live-sessions-api.md (check the route doesn't clash with existing `/api/course-sessions/...` routes)

### Implementation for User Story 2 (frontend)

- [X] T037 [P] [US2] Create the types and API calls (`listLiveSessions`, `completeSession`) in web/features/live-classes/types.ts and web/features/live-classes/api/live-classes-api.ts
- [X] T038 [P] [US2] Create `classifyFinishError(error)` returning `alreadyEnded`, `problem` or `forbidden` in web/features/live-classes/finish-errors.ts (contracts/live-sessions-api.md "Finish")
- [X] T039 [US2] Create `useLiveSessions(page)` (query keys, `refetchInterval` 30 s, refetch on focus) and `useFinishSession()` (invalidates the list; toast "Session finished" or "already ended"; remembers sessions this tab has just finished and ignores a later 404/409 for them, per the spec's double-click edge case) in web/features/live-classes/hooks/use-live-sessions.ts and web/features/live-classes/hooks/use-finish-session.ts (research R3, R9)
- [X] T040 [P] [US2] Create the warning dialog (title, body naming session and course, "Finish session" disabled while running, "Cancel" focused first) in web/features/live-classes/components/FinishSessionDialog.tsx, reusing `ConfirmDialog` from web/components/ui if it fits
- [X] T041 [P] [US2] Create the row (course link, session, teacher or "Unknown teacher", "Started at", running time updated every minute, Join and Finish buttons; Join is a link to `/live-classes/:liveClassroomId/watch`) in web/features/live-classes/components/LiveSessionRow.tsx
- [X] T042 [US2] Create web/pages/LiveClassesPage.tsx (loading skeleton, empty, error with Retry, rows, pagination, dialog) and its tests (states, cancel leaves the session, confirm calls complete and refetches) in web/pages/LiveClassesPage.test.tsx
- [X] T043 [US2] Route `/live-classes` to `LiveClassesPage` for Admins and keep the placeholder for others in web/App.tsx (FR-016)
- [X] T044 [P] [US2] Add `liveClasses.*`, `liveClasses.finishDialog.*`, `liveClasses.finished` and `liveClasses.alreadyEnded` to web/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: quickstart.md S3 passes.

---

## Phase 5: User Story 3 - Admin joins a live session to watch it (Priority: P2)

**Goal**: Join opens a view-only screen; the Admin watches and reads chat as a hidden observer.

**Independent Test**: quickstart.md S4.

**Depends on**: US2 (the Join button and the Finish dialog).

### Tests for User Story 3

- [X] T045 [P] [US3] Tests for `CreateObserverGrants`: each grant in the data-model.md "Observer token" table (`Hidden`, `CanSubscribe`, `CanPublish`, `CanPublishData`, no sources, `RoomAdmin`, room name) in tests/EducationPlatform.UnitTests/Infrastructure/LiveKit/LiveKitMediaPermissionsTests.cs
- [X] T046 [P] [US3] Token provider test: `GenerateObserverAsync` uses identity `observer-<userId:N>` and the observer grants, in tests/EducationPlatform.UnitTests/Infrastructure/LiveKit/LiveKitClassroomConnectionTokenProviderTests.cs
- [X] T047 [P] [US3] Handler tests (success with titles, course and session ids and start time; non-Admin → `Forbidden`; unknown → `NotFound`; closed → `ClassroomClosed`; nothing logged but the user and classroom ids) in tests/EducationPlatform.UnitTests/Application/LiveClassrooms/WatchLiveClassroomCommandHandlerTests.cs
- [X] T048 [P] [US3] Endpoint tests (200 fields, 403, 404, 409 ProblemDetails) in tests/EducationPlatform.UnitTests/Api/Endpoints/LiveClassrooms/WatchLiveClassroomEndpointTests.cs

### Implementation for User Story 3 (backend)

- [X] T049 [US3] Add `CreateObserverGrants(Guid classroomId)` with the grants of data-model.md "Observer token" (`Hidden`, `CanSubscribe`, `CanPublish`, `CanPublishData`, `CanPublishSources`, `RoomAdmin`, `Room`) to src/EducationPlatform.Infrastructure/LiveKit/LiveKitMediaPermissions.cs
- [X] T050 [US3] Add `GenerateObserverAsync(classroomId, userId, displayName, ct)` to src/EducationPlatform.Application/LiveClassrooms/Interfaces/IClassroomConnectionTokenProvider.cs and implement it in src/EducationPlatform.Infrastructure/LiveKit/LiveKitClassroomConnectionTokenProvider.cs with the identity from data-model.md "Observer token" (Identity row) and the T049 grants
- [X] T051 [US3] Create `WatchLiveClassroomCommand`, `WatchLiveClassroomResult`, `WatchLiveClassroomError` (Forbidden, NotFound, ClassroomClosed), `WatchLiveClassroomCommandValidator` (non-empty id) and `WatchLiveClassroomCommandHandler` in src/EducationPlatform.Application/LiveClassrooms/UseCases/Commands/WatchLiveClassroom/: Admin check via `ICurrentUser`, classroom must be `Open`, returns the token plus course and session ids, titles and the classroom's `CreatedAt`; logs only "Admin {UserId} started watching classroom {ClassroomId}" (research R4, R13)
- [X] T052 [US3] Create `WatchLiveClassroomResponse` in src/EducationPlatform.Api/Endpoints/LiveClassrooms/DTO/ and `POST /api/classrooms/{ClassroomId:guid}/watch` with policy `AdminOnly` in src/EducationPlatform.Api/Endpoints/LiveClassrooms/WatchLiveClassroomEndpoint.cs, mapping errors per contracts/classroom-watch-api.md (reuse `ClassroomProblems` for 409)

### Implementation for User Story 3 (frontend)

- [X] T053 [P] [US3] Add `watchClassroom(classroomId)` and `listClassroomMessages(classroomId)` with their types to web/features/live-classes/api/live-classes-api.ts and web/features/live-classes/types.ts
- [X] T054 [US3] Create `useWatchClassroom(classroomId)` in web/features/live-classes/hooks/use-watch-classroom.ts: gets the token, connects a `livekit-client` `Room` with auto-subscribe and no local tracks, tracks remote participants' camera and screen-share tracks, audio playback status (`AudioPlaybackStatusChanged`, `startAudio`), disconnection and `RoomEvent.Disconnected` with reason; exposes `retry()` that requests a fresh pass from the watch endpoint before reconnecting (never reuses the old one) and `disconnect()`; disconnects on unmount (research R4 "Reconnecting", R11)
- [X] T055 [US3] Create `useClassroomChat(classroomId, enabled)` in web/features/live-classes/hooks/use-classroom-chat.ts: on open read `totalCount` from page 1 and load the last page (the endpoint is oldest first); poll the current last page every 3 s while the tab is visible and move on to the next page when `totalCount` shows one; load the previous page on scroll to the top (contracts/classroom-watch-api.md "Chat while watching"); merge by id in send order; stop on 404/409 (session ended) and on 403 (access lost), reporting which (research R4 "Losing access while watching", R5)
- [X] T056 [P] [US3] Create the video grid (camera and screen-share tracks attached to `<video>`, remote audio attached, "No one is sharing video yet") in web/features/live-classes/components/ObserverStage.tsx
- [X] T057 [P] [US3] Create the read-only chat panel (author, time, text, stays at the bottom when already there, "No messages yet") in web/features/live-classes/components/ObserverChat.tsx
- [X] T058 [US3] Create web/pages/WatchClassroomPage.tsx: header with titles, running time, "Watching (hidden)" badge, Finish (T040 dialog, then back to `/live-classes`) and Leave; states connecting, ended (with Back), connection lost (Retry via `retry()`, Back), access lost (chat 403: disconnect, permission message, Back), "Turn on sound"; no publish or chat input controls anywhere (contracts/admin-ui.md "View-only screen")
- [X] T059 [US3] Add the Admin-only route `/live-classes/:classroomId/watch` in web/App.tsx and its page title in web/components/layout/AppHeader.tsx
- [X] T060 [P] [US3] Add `liveClasses.watch.*` to web/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: quickstart.md S4 passes.

---

## Phase 6: User Story 4 - Admin no longer sees the Students page (Priority: P2)

**Goal**: No "Students" for Admins (Admin+Teacher included); its address sends them to the dashboard.

**Independent Test**: quickstart.md S1 steps 1, 2 and 4.

- [X] T061 [P] [US4] Add `deniedRoles?: UserRole[]` to web/features/auth/components/RoleProtectedRoute.tsx (a user holding any denied role goes to `/`), with a test in web/features/auth/components/RoleProtectedRoute.test.tsx
- [X] T062 [US4] Set `excludedRoles: ['Admin']` on Students in web/components/layout/navigation.ts and `deniedRoles={['Admin']}` on the `/students` route in web/App.tsx

**Checkpoint**: quickstart.md S1 passes.

---

## Phase 7: Polish & Cross-Cutting Concerns

- [X] T063 Check that every new key exists in en, ro and ru with real translations (no English copies left in ro/ru) in web/i18n/locales/{en,ro,ru}/translation.json
- [X] T064 Run all quality gates (Commands above) and fix any failure
- [X] T065 Run quickstart.md S1–S5 in the browser (sign-in by the user), then stop the api and web previews
- [X] T066 Add an Implementation Notes section to specs/016-admin-courses-live-classes/spec.md with the quickstart results, fixes and any deviations from the plan

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)** → **Foundational (Phase 2)** → user stories.
- **US1 (Phase 3)** and **US2 (Phase 4)** depend only on Phase 2 and can run in parallel. Both edit
  navigation.ts, AppHeader.tsx, App.tsx and the translation files, so merge those edits one at a time.
- **US3 (Phase 5)** depends on US2 (Join button, Finish dialog, API module).
- **US4 (Phase 6)** depends only on Phase 2.
- **Polish (Phase 7)** after the stories you ship.

### Within Each Story

- Tests first, then models, then interfaces and handlers, then endpoints, then frontend.
- US1: T010, T011 → T012 → T013, T014 → T016 → T017 → T018; T015 before T016. Frontend T019, T020 → T021 → T022 → T023.
- US2: T032 → T033 → T034 → T035 → T036; frontend T037, T038 → T039 → T040, T041 → T042 → T043.
- US3: T049 → T050 → T051 → T052; frontend T053 → T054, T055 → T056, T057 → T058 → T059.

## Parallel Examples

### User Story 1

```text
T006, T007, T008, T009   (tests, different files)
T010, T011, T015         (models and LikePatterns)
T019, T020, T024         (frontend types/API, filter helpers, card)
```

### User Story 2

```text
T028, T029, T030, T031   (tests)
T037, T038               (frontend API and error mapping)
T040, T041               (dialog and row)
```

### User Story 3

```text
T045, T046, T047, T048   (tests)
T056, T057               (stage and chat panel)
```

## Implementation Strategy

### MVP First

1. Phase 1 and Phase 2.
2. Phase 3 (US1): Admins have one Courses list with search and filters. Validate with quickstart.md S2.

### Incremental Delivery

1. + US4 (Phase 6): a two-task change, worth shipping with the MVP.
2. + US2 (Phase 4): live sessions and Finish.
3. + US3 (Phase 5): the view-only screen.
4. Polish (Phase 7).

## Notes

- No schema change and no new dependency.
- Never log tokens, server URLs or chat contents (T051, T054).
- `.specify/feature.json` stays at 002; pass `016` to later commands.
