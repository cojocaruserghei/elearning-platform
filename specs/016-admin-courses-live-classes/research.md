# Research: Admin Navigation, Live Classes and One Courses View (016)

Every decision below was checked against the code as it is on 2026-12-06. File references are
repository-relative.

## R1. Listing live sessions

- **Decision**: A new Admin-only query, `GetLiveCourseSessions`, served at `GET /api/course-sessions/live`
  (policy `AdminOnly`). It returns every session in status `Live`, joined with its course title, the
  teacher's display name and its open `LiveClassroom`. Paged (`page`, `pageSize` 1–50, default 20), ordered
  by start time, oldest first, then by session id.
- **Rationale**: `GET /api/me/course-sessions` (010) already shows Admins every session and filters by
  status, but it requires a `from`/`to` window of at most 31 days
  (`GetMyCourseSessionsQueryValidator`) and doesn't say when a session actually went live. A session that
  started is live whatever its scheduled window, so a window filter could miss one. A dedicated query also
  keeps 010's contract unchanged.
- **Alternatives considered**: Call `/api/me/course-sessions?status=Live` with a wide window. Rejected
  because the 31-day limit and the missing start time make the list incomplete.

## R2. When a session went live

- **Decision**: `startedAt` is the `CreatedAt` of the session's `LiveClassroom`. Starting a session
  (`StartCourseSessionCommandHandler`) creates its classroom at the same moment. The running time is
  computed in the browser from `startedAt`.
- **Rationale**: `CourseSession` has no start-time field (only the scheduled `StartsAt` and `EndsAt`), and
  the classroom row already records the moment: `StartCourseSessionCommandHandler` calls
  `session.Start(now)` and `LiveClassroom.Create(..., now)` with the same `now`. No schema change.
- **Alternatives considered**: Add `CourseSession.StartedAt`. Rejected because it needs a migration and a
  backfill for data that already exists on the classroom.

## R3. Finish

- **Decision**: Finish calls the existing `POST /api/courses/{courseId}/sessions/{sessionId}/complete`
  (003). It already lets Admins complete any session (`CompleteCourseSessionCommandHandler`: `isAdmin ||
  isCourseTeacher`), closes the classroom, stops the recording (013) and sends the usual notifications.
- **"Already ended"**: The frontend treats `404` (session or course not found) and the `409` responses for
  a session that is no longer live ("Session cannot be completed.") as "This session has already ended",
  then refreshes the list. Other `409`s ("concurrent change") are retried once by the user with the usual
  problem message.
- **Double click**: The confirm button is disabled while the request runs. If a second request for the
  same session still gets through, its `404` or `409` is ignored when this tab has just finished that
  session (the success toast stays the only message), as the spec's double-click edge case requires.
  "Already ended" is shown only when this tab didn't finish the session itself.
- **Alternatives considered**: A new Admin "finish" endpoint. Rejected because it would duplicate 003's
  transition and its side effects.

## R4. Watching a session (view-only screen)

- **Decision**: A new command, `WatchLiveClassroom`, at `POST /api/classrooms/{classroomId}/watch` (policy
  `AdminOnly`). It checks the classroom is `Open` and returns a LiveKit token whose grants are:
  `RoomJoin`, `CanSubscribe = true`, `CanPublish = false`, `CanPublishData = false`, `RoomAdmin = false`,
  `Hidden = true`, no publish sources.
- **Participant identity**: `observer-<userId:N>`, never the Admin's normal identity (the user id). The
  same Admin can then watch without being mistaken for, or disconnecting, a normal classroom connection.
  A second watching tab of the same Admin replaces the first, which is LiveKit's rule for a repeated
  identity.
- **Token provider**: `IClassroomConnectionTokenProvider` gets a new method, `GenerateObserverAsync`. The
  grants are built by a new `LiveKitMediaPermissions.CreateObserverGrants`.
- **Rationale**: `VideoGrants.Hidden` ("Participant isn't visible to others", Livekit.Server.Sdk.Dotnet)
  makes the Admin invisible in every other client's participant list and count, which is what FR-015f
  asks for. Without publish rights there are no media controls to hide on the server side either.
  Recording (013) composes only visible participants, so the observer is not in recordings.
- **Losing access while watching**: LiveKit checks the pass only when connecting, so an Admin whose role is
  removed stays connected to the video until the next reconnect or the end of the session. The chat poll
  (R5) gets `403` within 3 seconds; the screen then disconnects from the room and shows the usual
  permission message with "Back to live classes". This is how FR-015d's "access is lost" is detected.
- **Reconnecting**: The pass has an expiry time. "Retry" after a lost connection always calls the watch
  endpoint again for a fresh pass before reconnecting; a `403`, `404` or `409` from it shows the matching
  state instead of retrying.
- **Alternatives considered**: Reuse `JoinLiveClassroom`. Rejected because it makes Admins moderators who
  can publish and are visible. Add a `mode=watch` flag to `JoinLiveClassroom`. Rejected because the two
  results differ in every grant and the endpoint policy differs (`AuthenticatedUser` vs `AdminOnly`).

## R5. Chat on the view-only screen

- **Decision**: The screen reads chat over HTTP from the existing
  `GET /api/classrooms/{classroomId}/messages` (004), which Admins may already read. That endpoint returns
  messages oldest first, so page 1 is the oldest page. On open the screen asks for page 1 (pageSize 50)
  only to read `totalCount`, then loads the last page (`ceil(totalCount / 50)`). Every 3 seconds while the
  tab is visible it asks for that last page again; when the returned `totalCount` shows that a new page
  has started, it also loads the next page and moves on to it. Messages are merged by id in send order.
  Earlier pages load only when the Admin scrolls up.
- **Rationale**: The frontend has no SignalR client (`package.json` has no `@microsoft/signalr`), and
  connecting to `ClassroomHub` adds the caller to presence (`IClassroomPresenceStore.AddConnectionAsync`) and
  announces `ParticipantJoined`, which would reveal the Admin. Polling keeps the hub untouched and the Admin
  hidden, at the cost of up to 3 seconds of delay, which the spec accepts ("as they arrive" with no
  reload).
- **Alternatives considered**: An observer mode in `ClassroomHub` that skips presence. Rejected for now:
  it needs a new npm dependency and hub changes for a read-only use. The full classroom screen
  (004 Gap 12) will add SignalR, and the view-only screen can switch to it then.

## R6. Course search and filters

- **Decision**: `GET /api/courses` (`GetCoursesQuery`) gets three optional parameters: `search` (course
  title, case-insensitive, any part; trimmed; at most 200 characters), `status` (`Draft`, `Published`,
  `Archived`, name, case ignored) and `teacherId` (GUID). They narrow the set the caller can already see,
  so they are harmless for Teachers and Students; only the Admin UI shows them.
  `ICourseRepository.GetPageAsync` takes a `CourseListFilter` record. The title match uses PostgreSQL
  `ILIKE` with `%`, `_` and `\` escaped.
- **Teacher name**: Each list item gains `teacherDisplayName` (nullable), read with the page in one
  query, so the Admin sees each course's teacher (FR-004).
- **Validation**: unknown status names → 400; `search` over 200 characters → 400; `teacherId` of a user who
  isn't a teacher simply matches nothing.
- **Rationale**: Paging stays server-side, so search and filters apply before paging (edge case
  "thousands of courses").
- **Alternatives considered**: Filtering in the browser. Rejected because it only sees one page. A
  separate Admin endpoint. Rejected because `GET /api/courses` already returns every course to Admins.

## R7. Teacher filter options

- **Decision**: The teacher filter reuses `useTeachers` (`features/users/hooks/use-teachers.ts`), the
  search-as-you-type teacher lookup that `TeacherPicker` uses, so deactivated teachers' courses stay
  filterable as long as the lookup returns them. If it doesn't, the filter keeps the chosen id from the
  address and shows "Unknown teacher".
- **Alternatives considered**: Building the option list from the current page of courses. Rejected
  because it only shows teachers on that page.

## R8. Navigation and route guards

- **Decision**:
  - `NavigationItem` gains `excludedRoles?: UserRole[]` (an Admin is never shown the item, even with
    another allowed role) and `labelKeyByRole?: Partial<Record<UserRole, string>>` (Admins see
    `navigation.allCourses` = "Courses").
  - "Students" and "Browse courses" get `excludedRoles: ['Admin']`.
  - `RoleProtectedRoute` gains `deniedRoles`; `/students` uses it to send Admins to `/`.
  - `CatalogPage` and `CatalogCoursePage` (public, outside `ProtectedRoute`) send a signed-in Admin to
    `/courses` and `/courses/:id`.
- **Rationale**: Today the menu shows an item when the user has any allowed role, so an Admin+Teacher
  would still see "Students". The Admin rule must win (BR-003).

## R9. Live classes refresh

- **Decision**: The live-session query refetches every 30 seconds, on window focus and right after a
  Finish (query invalidation). That keeps SC-003 (within 60 seconds) with margin.
- **Alternatives considered**: Push updates through SignalR. Rejected; no SignalR client yet (R5).

## R10. Route for the view-only screen

- **Decision**: `/live-classes/:classroomId/watch`, Admin-only (`RoleProtectedRoute allowedRoles={['Admin']}`).
  Course and session titles come from the live-session list cache, or from
  `GET /api/classrooms/{classroomId}` (004) when opened directly.
- **Alternatives considered**: `/classrooms/:id`. Rejected because that path is reserved for 004's full
  classroom screen (`features/schedule/classroom-link.ts`).

## R11. Browser audio

- **Decision**: When `livekit-client` reports that audio playback is blocked
  (`RoomEvent.AudioPlaybackStatusChanged`, `room.canPlaybackAudio === false`), the screen shows a
  "Turn on sound" button that calls `room.startAudio()`.

## R12. Archived courses and deactivated teachers

- **Finding**: A course can't be archived while one of its sessions is live (`ArchiveCourseCommandHandler`
  returns `ArchiveCourseError.SessionLive`). So the spec's edge case about a live session in an archived
  course can't happen; the spec is updated to say so. A deactivated teacher's live session is still listed
  and can be finished: neither the query nor completion checks the teacher's status.

## R13. Audit trail of watching

- **Decision**: The watch handler logs at Information level: "Admin {UserId} started watching classroom
  {ClassroomId}". It logs no token, URL or display name. No new table.
- **Rationale**: Hidden observation should leave a trace for operators without adding storage. This
  closes the "logging admin oversight" item left by `/speckit-clarify`.

## R14. Tests

- **Backend**: unit tests for the new query and command handlers (success and each error), validators,
  endpoints (status mapping), `CreateObserverGrants`, and the course filter in `GetCoursesQueryHandler`.
  The repository filter (`ILIKE` escaping) gets a unit test of the escaping helper; there are still no
  integration tests (constitution VI gap).
- **Frontend**: Vitest is set up (`npm test`, added by 010/014), so the plan adds tests for the
  navigation filter (Admin, Teacher, Student, Admin+Teacher), the Live classes page states and Finish
  flow, and the course filters' address sync. The constitution's "no frontend test framework" gap is out
  of date; this plan doesn't change the constitution.
