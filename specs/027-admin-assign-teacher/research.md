# Research: Admin Assigns the Teacher of an Existing Course (027)

Most of this feature already exists: the reassign use case and endpoint (001 FR-006b), the active-teacher
search (007 FR-010), the teacher's name on course list items and the Admin teacher filter (016, 020), the
notification publisher, live push and email outbox (011, 022, 025). The decisions below extend them. No Technical
Context item was left open.

## R1. Extend the existing reassign use case, not a new one

- **Decision**: keep `PUT /api/courses/{id:guid}/teacher` and `ReassignCourseTeacherCommandHandler`. The handler,
  after its existing checks, now also: refuses when the new teacher is the current one (`SameTeacher`), refuses
  when any session of the course is Live (`SessionLive`), adds a `CourseTeacherChange` entry, and calls the new
  `ICourseTeacherNotifier`, all before its single `SaveChangesAsync`.
- **Rationale**: 001 already owns the operation and its tests; the spec keeps the rule and adds to it (FR-003,
  FR-013, FR-015). One save gives "in the same save as the change" for the history and the notifications (FR-007,
  FR-015), and the existing retry on `ConcurrencyConflictException` (019 research R7) discards all of it with
  `IUnitOfWork.DiscardChanges()` before the second attempt, so nothing is added twice.
- **Alternatives considered**: a new `AssignCourseTeacher` use case (two operations for the same change); raising
  notifications from the endpoint (forbidden by 011 FR-004).

## R2. Order of checks and their errors

- **Decision**: Forbidden (not Admin) → NotFound → Archived → SessionLive → SameTeacher → InvalidTeacher.
  Endpoint mapping: 403, 404, 409 "Archived courses cannot be modified.", 409 "Complete the live session before
  changing the teacher.", 400 "The course already has this teacher.", 400 (existing text) for InvalidTeacher.
- **Rationale**: matches the order of the archive handler (status, then live sessions, then input). SameTeacher is
  a 400 like InvalidTeacher, because it is a wrong input, not a state conflict. The live-session text follows the
  archive endpoint's wording ("Complete the live session before archiving the course.") and the UI shows the
  spec's "End the live session first".
- **Alternatives considered**: a silent 200 for the same teacher (would write a history entry and notify both
  teachers about nothing, against SC-003).

## R3. Live-session check reads the course's sessions

- **Decision**: `ICourseSessionRepository.GetByCourseAsync` (untracked) and `Any(Status == Live)`, as archive does
  with its tracked variant.
- **Rationale**: no new query needed. A session started between the check and the save is a narrow race; like the
  003 overlap check, it has no database constraint. The former teacher would still be in that live class until it
  ends, and the classroom's own access check (`ClassroomAccessService`, which compares `course.TeacherId`) refuses
  them on the next join. Recorded as a known limitation in quickstart.
- **Alternatives considered**: locking the sessions (`GetByCourseForUpdateAsync` plus a version bump on each
  session) for a race that needs a session start in the same few milliseconds.

## R4. The history is a new entity with its own table

- **Decision**: `Domain/Entities/CourseTeacherChange` (sealed, factory `Create(courseId, changedByUserId,
  previousTeacherId, newTeacherId, changedAt)`, no update methods). Table `CourseTeacherChanges`, index on
  `(CourseId, ChangedAt)`, foreign key to `Courses` with **cascade** delete. Repository
  `ICourseTeacherChangeRepository` (`AddAsync`, `ListByCourseAsync`) in `Application/Courses/Interfaces`.
  Migration `AddCourseTeacherChanges`.
- **Rationale**: spec Key Entities and Data & Migrations: entries are never edited and are deleted with the
  course. Every other child of `Courses` uses `Restrict` because `HasContentAsync` blocks the delete of a course
  that has content (001 FR-014a). The history is not content: a Draft that was only reassigned must still be
  deletable, so cascade is the right behavior and `HasContentAsync` does not count it. User IDs are stored without
  foreign keys to `AspNetUsers`, as `CourseInvitation.InvitedByTeacherId` and `Course.TeacherId` are.
- **Alternatives considered**: a child collection on `Course` (loads the history on every course read); a
  JSON column on `Courses` (cannot be queried, and grows without limit on the most-read row); a general audit log
  (out of scope, 001 CHK008).

## R5. Notifications: two new types, one notifier

- **Decision**: `NotificationType.CourseAssigned = 12` (to the new teacher) and `NotificationType.CourseUnassigned
  = 13` (to the former teacher). One payload record `CourseTeacherChangedPayload(CourseId, CourseTitle)`, not
  combinable. `Application/Notifications/Interfaces/ICourseTeacherNotifier.cs` with
  `TeacherChangedAsync(Course course, Guid previousTeacherId, CancellationToken)`, implemented in
  `Application/Notifications/Services/CourseTeacherNotifier.cs`; it calls `INotificationPublisher.PublishAsync`
  twice, each with an email factory.
- **Rationale**: same shape as `SessionChangeNotifier` and `EnrollmentNotifier`. The publisher already skips
  unknown and deactivated users (`IRecipientDirectory.GetActiveRecipientsAsync`) and checks each recipient's email
  preference and language (FR-008, FR-009). Live delivery comes from `NotificationPushInterceptor` after the save
  commits (022). The type name `CourseUnassigned` describes what happened to the recipient; the UI text is
  "... was moved to another teacher".
- **Alternatives considered**: one type with a role flag in the payload (one type per wording is the 011 pattern);
  combining (a teacher change is rare and must never merge with another course's change).

## R6. Emails

- **Decision**: `Application/Notifications/Emails/CourseAssignedEmail.cs` and `CourseUnassignedEmail.cs`
  (`RecipientName`, `CourseId`, `CourseTitle`), and templates
  `Infrastructure/Email/Templates/{CourseAssigned,CourseUnassigned}/{en,ro,ru}.{subject,txt,html}.liquid` modelled
  on `SessionScheduled`. Only `CourseAssigned` links to `{{ appUrl }}/courses/{{ courseId }}`; `CourseUnassigned`
  has no course link (spec US2 #2). Both get the unsubscribe link from `QueueEmail`.
- **Rationale**: the renderer picks the template by `TemplateName` and the recipient's language (011 FR-010).
- **Alternatives considered**: none.

## R7. Teacher name and status on the course

- **Decision**:
  - **Course details**: `GetCourseByIdQueryHandler` returns a new `CourseDetails(Course, TeacherDisplayName,
    TeacherIsActive)` model instead of the bare `Course`. `TeacherIsActive` is filled only for Admins (null
    otherwise). `GetCourseByIdResponse` gains `TeacherDisplayName` and `TeacherIsActive`. The name and status come
    from a new `IUserProfileRepository.GetTeacherSummaryAsync(userId)` (display name and `IsActive`, one query).
  - **Course list**: `CourseRepository.GetPageAsync` already left-joins the teacher for the name (016 FR-004);
    the join also selects `teacher.IsActive`. `CourseListItem` and `CourseListItemResponse` gain `TeacherIsActive`,
    which the handler clears to null for non-Admins.
  - **Filter**: `CourseListFilter` gains `bool InactiveTeacherOnly`; `GetCoursesRequest` gains `inactiveTeacher`
    (`true` to filter). The handler applies it only for Admins and ignores it for others. A course whose teacher row
    is missing counts as inactive.
- **Rationale**: FR-001, FR-010, FR-017. FR-010 is already met by 016's teacher name on list items, so only the
  inactive flag and filter are new there. Keeping `TeacherIsActive` Admin-only matches the spec's Roles table.
- **Alternatives considered**: a separate "teacher of course" endpoint (an extra request on every page load);
  sending `TeacherIsActive` to everyone (tells students about staff account status).

## R8. The clash check is a read-only query

- **Decision**: new query `GetCourseTeacherClashes` in `Application/Courses/UseCases/Queries/`, endpoint
  `GET /api/courses/{id:guid}/teacher-clashes?teacherId={guid}` (AdminOnly). New repository method
  `ICourseSessionRepository.GetTeacherClashesAsync(courseId, teacherId, now)` returns pairs: each Scheduled session
  of this course that ends after `now`, with each Scheduled or Live session of another course taught by `teacherId`
  whose range overlaps it (`a.StartsAt < b.EndsAt && b.StartsAt < a.EndsAt`, so back-to-back don't overlap, 003
  FR-003b). Ordered by this course's session start, then the other session's start. Errors: Forbidden, NotFound,
  InvalidTeacher (not an active Teacher).
- **Rationale**: FR-016: the warning is advice before confirming, so it is a separate read the dialog calls after
  a teacher is selected; the change itself does not re-check it (spec edge case). The overlap test is the same
  expression as `HasOverlappingSessionAsync`.
- **Alternatives considered**: returning clashes from the PUT and asking again (a write that may not apply is
  harder to reason about); a client-side check (the Admin cannot read another teacher's sessions in one call).

## R9. The history query

- **Decision**: new query `GetCourseTeacherChanges`, endpoint `GET /api/courses/{id:guid}/teacher-changes`
  (AdminOnly), all entries newest first, with the three users' display names resolved in one
  `IUserProfileRepository.GetDisplayNamesAsync` call. A missing user gives a null name and the client shows the
  translated "Unknown user". Errors: Forbidden, NotFound.
- **Rationale**: FR-015. Volume is tiny (a course changes teacher a handful of times), so no paging; this can be
  added later without breaking the shape by wrapping the list.
- **Alternatives considered**: embedding the history in `GET /api/courses/{id}` (extra work on every course read,
  and teachers must not see it).

## R10. Frontend

- **Decision**:
  - `features/courses/components/CourseTeacherSection.tsx` on the Details tab: the teacher's name with an
    "Inactive teacher" badge for Admins, and for Admins on non-Archived courses a "Change teacher" button.
  - `features/courses/components/ChangeTeacherDialog.tsx`: reuses `TeacherPicker` (007) with the current teacher
    excluded, then calls the clash query and shows the warning list, then confirms. Uses
    `useReassignCourseTeacher` (mutation, invalidates `coursesQueryKeys`) and `useCourseTeacherClashes`.
  - `features/courses/components/TeacherChangeHistory.tsx`: Admin-only list using `useCourseTeacherChanges`, with
    "No changes yet".
  - `CourseCard` shows the "Inactive teacher" badge; `CourseFilters` gains an Admin-only "Inactive teacher only"
    checkbox that maps to `inactiveTeacher=true`, kept in the URL like the other 020 filters.
  - `features/notifications/`: the two new types in `types.ts`, their text in `notification-text.ts`, targets in
    `notification-target.ts` (`CourseAssigned` → `/courses/{id}`; `CourseUnassigned` → none, so the item is not a
    link), icons in `notification-icons.ts`.
  - The former teacher's open page: the 007 edge case already shows "You no longer own this course" on 403/404
    from a course action; no change beyond checking it.
  - New keys in en, ro and ru.
- **Rationale**: Principle VII layout and the existing 007/016/020 components.
- **Alternatives considered**: a separate page for the teacher change (the spec puts it on the Details tab).

## R11. Testing

- **Decision**: unit tests for `CourseTeacherChange.Create` (empty IDs, same teacher), the reassign handler (new
  errors `SameTeacher` and `SessionLive`; history added and notifier called once on success; neither on each
  failure; retry discards and re-adds once), `CourseTeacherNotifier` (two requests, right recipients, types, email
  factories), the two new query handlers (each error, ordering, missing names), the endpoints (each error mapped),
  `GetCoursesQueryHandler` (inactive filter applied only for Admins; `TeacherIsActive` cleared for others),
  `GetCourseByIdQueryHandler` (name for all, status for Admins only). Vitest for the notification text and targets,
  the dialog flow (picker → clashes → confirm, errors), and the filter's URL mapping. Repository queries
  (clash overlap edges, inactive join) are checked in quickstart against the live stack, as integration tests are a
  known gap (constitution VI).
- **Rationale**: Principle VI, following the tests of 001, 016 and 025.
