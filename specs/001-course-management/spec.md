# Feature Specification: Course Management

**Feature Branch**: `feature/course_management` (historical; merged into `main`)

**Created**: 2026-12-04

**Status**: migrated; updated 2026-12-05 after the gap work (tasks T033–T069)

**Input**: Reverse-engineered from existing code. Sources:
- `src/EducationPlatform.Domain/Entities/Course.cs`
- `src/EducationPlatform.Application/Courses/`
- `src/EducationPlatform.Api/Endpoints/Courses/`
- `frontend/education-platform-web/src/{features/courses,pages/Course*}`
- the unit tests in `tests/EducationPlatform.UnitTests/**/Courses/`

> This spec describes what the system **does today**, not what it should ideally do. Where behavior
> looks unintended or is missing, it is recorded under [Known Gaps](#known-gaps) and not silently
> "fixed" here.

## Clarifications

### Session 2026-12-04

- Q: What happens when a course that still has sessions is archived? → A: Archiving returns 409 while any of its sessions is Live. Otherwise the course is archived and its Scheduled sessions are cancelled in the same save.
- Q: Can an admin move a course to a different teacher? → A: Yes. An admin-only action sets the course's teacher to another active Teacher. The previous teacher loses access, and the sessions stay with the course.
- Q: Can an enrolled student still open a course after it is unpublished or archived? → A: Yes. Students with an Active enrollment can list and open the course, read-only, in any status. Other students see only Published courses.
- Q: Can a course with actively enrolled students be unpublished? → A: Yes. Unpublishing stays allowed. It stops new enrollments, and enrolled students keep read-only access.
- Q: Can an archived course be brought back? → A: Yes, by an admin only. Restoring moves the course back to Draft. Cancelled sessions stay cancelled, and enrollments are kept.
- Q: Can a teacher delete a Draft created by mistake? → A: Yes, the owning teacher or an admin, only while the course is Draft and has no sessions, no enrollments and no materials (012). Otherwise 409 "archive it instead". *(Flow modeling 2026-12-04.)*
- Q: Can the course description be formatted? → A: Yes, as Markdown, rendered safely. The 4000-character limit counts the Markdown source. *(Flow modeling 2026-12-04.)*
- Q: What happens to pending invitations (008) when a course is unpublished or archived? → A: They are revoked for good, in the same save. *(Flow modeling 2026-12-04.)*

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Create a course (Priority: P1)

A teacher creates a new course for themselves, or an administrator creates a course and assigns it
to a teacher. Every new course starts as a Draft, so students can't see it until it is published.

**Why this priority**: Nothing else in the platform works without courses. Sessions,
enrollments and live classrooms all hang off a course.

**Independent Test**: As a teacher, call `POST /api/courses` with a title. The response is
201 with a Draft course owned by that teacher.

**Acceptance Scenarios**:

1. **Given** a signed-in Teacher, **When** they create a course with a title and no teacher ID, **Then** the course is created as Draft with the teacher as owner.
2. **Given** a signed-in Admin, **When** they create a course with a valid active teacher's ID, **Then** the course is created as Draft and owned by that teacher.
3. **Given** a signed-in Admin, **When** they create a course without a teacher ID, **Then** the request is rejected (400).
4. **Given** a signed-in Teacher, **When** they include any teacher ID (even their own), **Then** the request is rejected (400).
5. **Given** the teacher ID belongs to a user who doesn't exist, is inactive, or isn't a Teacher, **When** an Admin creates the course, **Then** the request is rejected (400).
6. **Given** a Student, **When** they try to create a course, **Then** the request is refused (403, by the `TeacherOrAdmin` policy).

---

### User Story 2 - Publish, unpublish, archive, restore and delete a course (Priority: P1)

The owning teacher or an administrator controls when a course becomes visible to students
(publish), takes it back to Draft (unpublish), or retires it for good (archive).

**Why this priority**: Publishing is how a course reaches students. Archiving is how it is retired,
because a course can be deleted only while it is an empty Draft (FR-014a).

**Independent Test**: Create a Draft course and publish it. A student can now see it. Unpublish it,
and the student can't see it any more. Archive it, and every further change is refused except an Admin's
restore.

**Acceptance Scenarios**:

1. **Given** a Draft course, **When** its owner or an Admin publishes it, **Then** it becomes Published (200).
2. **Given** a course that is not Draft, **When** someone publishes it, **Then** 409 with "Only draft courses can be published."
3. **Given** a Published course, **When** its owner or an Admin unpublishes it, **Then** it returns to Draft (200).
4. **Given** a course that is not Published, **When** someone unpublishes it, **Then** 409 with "Only published courses can be unpublished."
4a. **Given** a Published course with Active enrollments, **When** its owner or an Admin unpublishes it, **Then** it returns to Draft (200). New students can no longer enroll (002 FR-002), and enrolled students keep read-only access (FR-009). This is intended (clarified 2026-12-04).
5. **Given** a Draft or Published course, **When** its owner or an Admin archives it, **Then** it becomes Archived (200).
6. **Given** an Archived course, **When** someone archives it again, **Then** 409 with "The course is already archived."
6a. **Given** a course with a Live session, **When** someone archives it, **Then** 409 with "Complete the live session before archiving the course." *(Clarified 2026-12-04.)*
6b. **Given** a course with Scheduled sessions and none Live, **When** it is archived, **Then** the course becomes Archived and every Scheduled session becomes Cancelled in the same save. Completed and Cancelled sessions are left as they are. *(Clarified 2026-12-04.)*
6c. **Given** an Archived course, **When** an Admin restores it, **Then** it becomes Draft (200). Sessions cancelled by archiving stay Cancelled, and enrollments are unchanged. **Given** a course that isn't Archived, **Then** 409 with "Only archived courses can be restored." **Given** a Teacher, even the owner, **Then** 403. *(Clarified 2026-12-04.)*
6d. **Given** an empty Draft course (no sessions, enrollments or materials), **When** its owner or an Admin deletes it, **Then** it is removed (204). **Given** a Draft with sessions or enrollments, **Then** 409 with "Course has content; archive it instead." **Given** a course that isn't Draft, **Then** 409 with "Only draft courses can be deleted." *(Flow modeling 2026-12-04.)*
7. **Given** a teacher who doesn't own the course, **When** they try any of these actions, **Then** 403.
8. **Given** a course ID that doesn't exist, **When** any of these actions is attempted, **Then** 404.

---

### User Story 3 - Edit course details and reassign the teacher (Priority: P2)

The owning teacher or an administrator changes a course's title and description. This works while
the course is Draft or Published, but not once it is archived.

**Why this priority**: Needed to fix mistakes, but a course is usable without it.

**Independent Test**: `PUT /api/courses/{id}` with a new title returns 200 with the trimmed title and
a newer `updatedAt`.

**Acceptance Scenarios**:

1. **Given** a Draft or Published course, **When** its owner or an Admin updates the title and description, **Then** the values are saved trimmed and `updatedAt` is refreshed.
2. **Given** an Archived course, **When** someone updates it, **Then** 409 with "Archived courses cannot be modified."
3. **Given** another teacher's course, **When** a teacher updates it, **Then** 403.
4. **Given** an empty title, a title over 200 characters, or a description over 4000 characters, **When** submitted, **Then** validation fails (400).
5. **Given** a Draft or Published course, **When** an Admin reassigns it to another active Teacher, **Then** it keeps its status, gets the new `teacherId` and a newer `updatedAt` (200), and the previous teacher now gets 404 for it. **Given** a Teacher, even the owner, **Then** 403. **Given** a user who isn't an active Teacher, **Then** 400. **Given** an Archived course, **Then** 409. *(Clarified 2026-12-04.)*

---

### User Story 4 - Browse courses, filtered by role (Priority: P1)

Each signed-in user sees a paged list of the courses they're allowed to see, newest first. Admins
see every course, teachers see their own courses in any status, and students see only published
courses.

**Why this priority**: This is the main way into the course area for every role, and the only course
screen students have today.

**Independent Test**: Sign in as each role and open `/courses`. Each one sees only its allowed set, and
paging moves through the total.

**Acceptance Scenarios**:

1. **Given** an Admin, **When** they open the course list, **Then** all courses in every status are listed.
2. **Given** a Teacher, **When** they open the list, **Then** only courses they own are listed, including Draft and Archived ones.
3. **Given** a Student, **When** they open the list, **Then** all Published courses are listed, from every teacher, plus any Draft or Archived course they have an Active enrollment in. *(The enrollment part was clarified 2026-12-04.)*
4. **Given** more courses than fit on one page, **When** the user moves through the pages, **Then** courses are ordered newest first and the page counter shows the current page and total pages.
5. **Given** a page number below 1 or a page size outside 1–100, **When** requested, **Then** validation fails (400).
6. **Given** no visible courses, **When** the list opens, **Then** an empty state message is shown.

---

### User Story 5 - View a single course (Priority: P2)

A user opens one course to see its title, description, status and dates.

**Why this priority**: The detail page is where future features (sessions, enrollment) will attach.

**Independent Test**: Click a course in the list. `/courses/{id}` shows its details and offers a link
back to the list.

**Acceptance Scenarios**:

1. **Given** an Admin, **When** they open any course, **Then** its details are shown.
2. **Given** a Teacher, **When** they open a course they own, **Then** its details are shown. **When** they open another teacher's course, **Then** 404.
3. **Given** a Student, **When** they open a Published course, or a Draft or Archived course they have an Active enrollment in, **Then** its details are shown. **When** the course is Draft or Archived and they aren't actively enrolled, **Then** 404. *(The enrollment part was clarified 2026-12-04.)*
4. **Given** a course that doesn't exist, **When** it is opened, **Then** 404.

---

### Edge Cases

- Titles and descriptions are trimmed before they are saved. A title made only of whitespace is rejected.
- A teacher can't create a course for anyone, *including themselves by ID*. Sending any teacher ID is rejected.
- A course the user isn't allowed to see returns **404, not 403**, so outsiders can't tell whether it exists.
- Unpublishing returns a course to Draft. There is no separate "Unpublished" status. It is allowed even when students are actively enrolled. Their enrollments stay Active, and they keep read-only access (clarified 2026-12-04).
- Only an Admin can bring a course back from Archived, and only to Draft (FR-007a).
- An archived course still appears in its teacher's list and the admin list.
- Archiving at the same moment as a session of the course is started or changed: whichever save comes second gets 409 and changes nothing (FR-006a). The result is either an Archived course whose sessions are Cancelled, or a Live session and a course that is still not archived. Both sides answer 409: the archive with "Course cannot be archived.", a session command with "Session was changed by another request." (003 T049).
- Deleting a Draft at the same moment a session or enrollment is added to it: the delete is refused by the database, but today the API answers 500 instead of the `HasContent` 409 (Gap 17). No data is lost.
- A user with no recognized role gets an empty list and 404 for any single course.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The system MUST let Teachers create courses owned by themselves, and Admins create courses owned by a teacher they choose.
- **FR-002**: The system MUST reject course creation when the target owner doesn't exist, is inactive, or lacks the Teacher role.
- **FR-003**: Course titles MUST be 1–200 characters after trimming, and descriptions are optional, up to 4000 characters.
- **FR-004**: Every new course MUST start in Draft status.
- **FR-005**: Only the owning teacher or an Admin MUST be able to update, publish, unpublish or archive a course.
- **FR-006**: The system MUST allow publishing only from Draft, unpublishing only from Published, and archiving from any status except Archived.
- **FR-006a**: Archiving MUST be refused (409 ProblemDetails) while any session of the course is Live. When archiving succeeds, every Scheduled session of the course MUST be cancelled in the same save (see 003). If a session of the course is started or changed while it is being archived, the later of the two saves MUST fail (409), so a course is never left Archived with a Live session. *(Clarified 2026-12-04. The session side answers 409 since 2026-12-05, 003 T049.)*
- **FR-006b**: An Admin MUST be able to reassign a Draft or Published course to another active user in the Teacher role. The new teacher is checked the same way as at creation (400 if the user doesn't exist, is inactive, or isn't a Teacher), and `updatedAt` is refreshed. Teachers can't reassign (403). The previous teacher then sees the course as any other teacher's course (404). Sessions and enrollments stay with the course. *(Clarified 2026-12-04.)* Feature 027 (`specs/027-admin-assign-teacher/`) extends this: it also refuses a change while a session of the course is Live (409) and a change to the current teacher (400), records each change, and notifies both teachers.
- **FR-007**: The system MUST refuse any change to an Archived course, except an Admin restoring it (FR-007a).
- **FR-007a**: An Admin MUST be able to restore an Archived course to Draft. Restoring doesn't reopen cancelled sessions or change enrollments. Teachers can't restore (403), and restoring a course that isn't Archived returns 409. *(Clarified 2026-12-04.)*
- **FR-008**: The system MUST record `createdAt`, and update `updatedAt` on every change, using server time in UTC.
- **FR-009**: The course list MUST be filtered by role: Admin sees all, Teacher sees own, and Student sees Published courses plus courses in any status where they have an Active enrollment (read-only). *(The enrollment part was clarified 2026-12-04.)*
- **FR-010**: The course list MUST be paged (page ≥ 1, page size 1–100, default 10) and ordered by creation time, newest first, with ID as a tie-breaker.
- **FR-011**: The list response MUST include the total count, page number, page size and total pages.
- **FR-012**: Viewing a single course MUST follow the same visibility rules as the list, and courses the user can't see MUST return 404.
- **FR-013**: Status conflicts MUST return 409 with a ProblemDetails body that explains the rule.
- **FR-014**: Courses MUST NOT be hard-deleted, except per FR-014a. Archiving takes their place.
- **FR-014a**: The owning Teacher or an Admin MUST be able to delete a Draft course that has no sessions, no enrollments and no materials (`DELETE /api/courses/{id}` → 204). Otherwise 409 ProblemDetails: "Course has content; archive it instead." when it has sessions, enrollments or materials, and "Only draft courses can be deleted." when it isn't Draft. *(Flow modeling 2026-12-04. The materials check waits on 012. A session or enrollment added during the delete gets 500 instead of 409, see Gap 17. UI in [007](../007-course-management-ui/spec.md).)*
- **FR-015**: The frontend MUST show the paged list (10 per page) with loading, error with retry, and empty states, and a details page with a link back to the list.
- **FR-016**: Course screens MUST be reachable only by signed-in users (`ProtectedRoute`) and appear in the navigation for Admin, Teacher and Student.
- **FR-017**: All course screen text MUST go through i18next (`courses.*` and `common.*` keys).
- **FR-018**: The course description MUST be treated as Markdown and rendered without raw HTML on every screen ([007](../007-course-management-ui/spec.md), [006](../006-public-course-catalog/spec.md)). *(Flow modeling 2026-12-04.)*
- **FR-019**: Unpublishing or archiving a course MUST revoke all its Pending invitations ([008](../008-course-invitations/spec.md)) in the same save. *(Flow modeling 2026-12-04; implemented by 008 on 2026-12-06.)*

### Key Entities

- **Course** (existing, `Domain/Entities/Course.cs`): ID, Title, optional Description, TeacherId
  (the owner, linked to an `ApplicationUser`), Status, CreatedAt, UpdatedAt. Owns a read-only
  collection of **CourseSessions**, which are specified separately.
- **CourseStatus** (existing enum): `Draft = 1`, `Published = 2`, `Archived = 3`.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| List courses | ✅ all | ✅ own only | ✅ Published, plus any with an Active enrollment | `TeacherId == current user` for teachers |
| View course | ✅ | ✅ own only | ✅ Published, plus any with an Active enrollment | hidden → 404 |
| Create course | ✅ must pick a teacher | ✅ for self only | ❌ (403) | owner must be an active Teacher |
| Update details | ✅ | ✅ own only | ❌ (403) | not when Archived |
| Publish / Unpublish | ✅ | ✅ own only | ❌ (403) | status rules below |
| Archive | ✅ | ✅ own only | ❌ (403) | not when already Archived; not while a session is Live |
| Restore from Archived | ✅ | ❌ (403) | ❌ (403) | only from Archived, to Draft |
| Reassign teacher | ✅ | ❌ (403) | ❌ (403) | new owner must be an active Teacher; not when Archived |
| Delete | ✅ | ✅ own only | ❌ (403) | Draft only, with no sessions, enrollments or materials |

## Business Rules & State Transitions

```text
          create
            │
            ▼
   ┌──── Draft ◄──── unpublish ────┐
   │        │                      │
   │     publish                   │
   │        ▼                      │
   │    Published ─────────────────┘
   │        │
 archive  archive
   │        │
   └──► Archived  (no changes)
            │
         restore (Admin only)
            ▼
          Draft
```

- **BR-001**: Only a Draft course can be published; otherwise 409.
- **BR-002**: Only a Published course can be unpublished; otherwise 409.
- **BR-003**: A course that is already Archived can't be archived again (409) or changed in any way (409 for updates).
- **BR-003a**: Archive also needs no Live session in the course (409), and cancels the course's Scheduled sessions.
- **BR-003b**: Restore needs Archived (otherwise 409) and an Admin (otherwise 403), and moves the course to Draft.
- **BR-003c**: Delete needs Draft (otherwise 409) and no sessions or enrollments (otherwise 409), and removes the row.
- **BR-003d**: Reassigning the teacher needs an Admin (otherwise 403), a course that isn't Archived (otherwise 409) and an active Teacher as the new owner (otherwise 400). The status doesn't change. Since 027 it also needs no Live session (otherwise 409) and a teacher other than the current one (otherwise 400); see `specs/027-admin-assign-teacher/spec.md`.
- **BR-004**: These rules are enforced twice. The handlers return an `InvalidStatus` or `Archived` error, and the domain entity throws `InvalidOperationException` as a backstop.

## API Surface

| Operation | Route | Policy | Success | Failures |
|-----------|-------|--------|---------|----------|
| List | `GET /api/courses?pageNumber&pageSize` | AuthenticatedUser | 200 paged list | 400 invalid paging |
| Get | `GET /api/courses/{id:guid}` | AuthenticatedUser | 200 | 404 (missing or hidden) |
| Create | `POST /api/courses` | TeacherOrAdmin | 201 + `Location` + the course | 400 validation; 400 ProblemDetails (teacher required, teacher assignment not allowed, invalid teacher); 403 |
| Update details | `PUT /api/courses/{id:guid}` | TeacherOrAdmin | 200 | 400, 403, 404, 409 archived |
| Publish | `POST /api/courses/{id:guid}/publish` | TeacherOrAdmin | 200 | 400 empty ID, 403, 404, 409 |
| Unpublish | `POST /api/courses/{id:guid}/unpublish` | TeacherOrAdmin | 200 | 400 empty ID, 403, 404, 409 |
| Archive | `POST /api/courses/{id:guid}/archive` | TeacherOrAdmin | 200 | 400 empty ID, 403, 404, 409 (already archived, Live session, sessions changed meanwhile) |
| Restore | `POST /api/courses/{id:guid}/restore` | AdminOnly | 200 | 403, 404, 409 not archived |
| Reassign teacher | `PUT /api/courses/{id:guid}/teacher` | AdminOnly | 200 | 400 invalid teacher, 403, 404, 409 archived |
| Delete | `DELETE /api/courses/{id:guid}` | TeacherOrAdmin | 204 | 403, 404, 409 not Draft or has content |

Every 409, and every rule failure on create and reassign, is a ProblemDetails body with a `title` naming
the action ("Course cannot be archived.") and a `detail` stating the rule.

Each course is returned with: `id`, `title`, `description`, `teacherId`, `status` (as a string),
`createdAt`, `updatedAt`.

## Data & Migrations

- **Table**: `Courses`, created by migration `20261130222144_AddCourseManagement`.
- **Columns**: `Title` (required, max 200), `Description` (max 4000), `Status` (stored as an integer),
  `CreatedAt` and `UpdatedAt` (`timestamp with time zone`).
- **Foreign keys**: `TeacherId` → `AspNetUsers.Id`. Delete is restricted, so a teacher who owns
  courses can't be deleted.
- **Indexes**: `IX_Courses_TeacherId` and `IX_Courses_Status`, matching the role filters.
- **Concurrency**: `CourseSessions` rows carry PostgreSQL's `xmin` as an optimistic concurrency token
  (migration `20261204232005_AddCourseSessionConcurrencyToken`), so archiving and a session change can't
  both win (FR-006a). `xmin` is a system column: the migration's C# has an `AddColumn`, but the generated
  SQL doesn't change the table.
- **Retention**: courses are never deleted, except an empty Draft with no sessions, enrollments or
  materials (FR-014a). Archived rows stay in the table.

## Frontend Experience

- **Routes**:
  - `/courses`: `CoursesPage`, a paged card list with "updated at" dates and previous/next buttons.
  - `/courses/:id`: `CourseDetailsPage`, showing the course information and a back link.
- **Access**: both routes sit inside `ProtectedRoute`. The navigation shows "Courses" to all three roles.
- **States**: loading, error (the message, or `common.unexpectedError`) with a retry button, an empty
  list (`courses.empty`), and a missing description (`courses.noDescription`).
- **Data**: `useCourses` and `useCourse` (TanStack Query, key factory `coursesQueryKeys`) call
  `coursesApi` through `apiClient`.
- **Read-only**: the UI has no create, edit, publish, unpublish or archive actions yet.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Every allowed status change in the diagram succeeds, and every forbidden one returns 409. This is covered by the handler and domain unit tests.
- **SC-002**: Each role sees exactly its allowed set of courses in both the list and single-course views. Covered by `GetCourseByIdQueryHandlerTests` and `GetCoursesQueryHandlerTests`, and against PostgreSQL by `CourseRepositoryTests`.
- **SC-003**: A teacher can never read or change another teacher's course through the API.
- **SC-004**: The course list loads a page of at most 10 courses with correct total pages.

## Assumptions

- The roles are exactly `Admin`, `Teacher` and `Student`. A user with several roles is treated as
  the most privileged one, checked in the order Admin, then Teacher, then Student.
- Ownership can be transferred only by an Admin (FR-006b, clarified 2026-12-04).
- Reassigning a course can leave the new teacher with overlapping sessions. 003's overlap rule is checked only when sessions are created or rescheduled.
- Hiding a course with 404 instead of 403 is assumed to be a deliberate choice to avoid revealing
  that it exists. The code has no comment saying so.
- Course sessions, enrollments and live classrooms are separate features that depend on this one.

## Known Gaps

Gaps 1–16 were found while migrating (2026-12-04). Gaps 17–18 were found while closing them. Numbers are
kept stable so tasks and commits can refer to them.

### Open

8. **The frontend is read-only.** There is no UI for creating, editing, publishing, unpublishing,
   archiving, restoring, deleting or reassigning courses, even though the API supports all of them.
   Specified in [007](../007-course-management-ui/spec.md).
15. **The delete check doesn't include materials yet.** FR-014a's "no materials" part waits on 012.
    Sessions and enrollments are checked.
16. ~~**Unpublish and archive don't touch invitations.**~~ Closed 2026-12-06: 008 revokes Pending
    invitations in the same save (FR-019).
17. **A delete that races with new content answers 500.** If a session or enrollment is added between
    the delete's content check and its save, the foreign key (`Restrict`) refuses the delete. Nothing
    translates that database error, so the client gets 500 instead of the `HasContent` 409. No data is lost.

### Resolved (2026-12-05)

| Gap | What it was | Fixed by |
|-----|-------------|----------|
| 1 | Create returned a `string` error and a bare 400 | `CreateCourseError` enum and ProblemDetails messages; 201 now carries the body (T037–T039) |
| 2 | No handler tests for the course list | `GetCoursesQueryHandlerTests` (T056) |
| 3 | No endpoint tests for Create, Update, Get by ID and List | Endpoint tests for all four (T035, T057, T061, T068) |
| 4 | Thin create handler tests | 11 cases covering every `CreateCourseError` (T034) |
| 5 | Archive and Unpublish had no validator | `ArchiveCourseCommandValidator`, `UnpublishCourseCommandValidator` (T040, T045) |
| 6 | Four course classes weren't `sealed` | Sealed, including `GetCourseByIdEndpoint` (T070) |
| 7 | Two overlapping validator test files | Split into one file per validator (T036) |
| 9 | `ro` and `ru` missed 13 `courses.*` keys | Keys added (T071) |
| 10 | No PostgreSQL test for paging, ordering and role filters | `CourseRepositoryTests` (T060) |
| 11 | Archiving ignored sessions | Live → 409; Scheduled → Cancelled; `xmin` token for the race (T041, T046–T048) |
| 12 | No way to reassign a course | `PUT /api/courses/{id:guid}/teacher` (T062–T066) |
| 13 | Enrolled students lost their course | List and single-course view include Active enrollments (T056–T060, T067–T069) |
| 14 | Archiving couldn't be undone | Admin-only restore to Draft (T042, T043, T049, T051, T052) |
| 15 | Draft courses couldn't be deleted | `DELETE /api/courses/{id:guid}`; materials still open, see above (T044, T050, T053, T054) |
| 18 | A session command that lost the archive race answered 500 | Session commands catch `ConcurrencyConflictException` and answer 409 `ConcurrentChange`; an Archived course gets 409 "Course is archived." (003 T042, T049) |

> Frontend course management (Gap 8) was built in [007-course-management-ui](../007-course-management-ui/spec.md):
> create, edit, publish, unpublish, archive, restore and delete, and the roster. Invitations, materials
> and FAQ are still missing (see 007 Known Gaps).
> The public catalog is [006-public-course-catalog](../006-public-course-catalog/spec.md).
