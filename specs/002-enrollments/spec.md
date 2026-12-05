# Feature Specification: Enrollments

**Feature Branch**: `feature/course_enroll` (historical; merged into `main`)

**Created**: 2026-12-04

**Status**: migrated; updated 2026-12-05 after the gap work (tasks T026–T030, T032, T034–T036)

**Input**: Reverse-engineered from existing code. Sources:
- `src/EducationPlatform.Domain/Entities/Enrollment.cs`
- `src/EducationPlatform.Application/Enrollments/`
- `src/EducationPlatform.Api/Endpoints/Enrollments/`
- `EducationPlatformDbContext.SaveChangesAsync`
- the unit tests in `tests/EducationPlatform.UnitTests/**/Enrollments/`

**Depends on**: [001-course-management](../001-course-management/spec.md). Only Published courses
accept enrollments.

> This spec describes what the system **does today**. Behavior that looks unintended or undefined is
> listed under [Known Gaps](#known-gaps) rather than corrected here.

## Clarifications

### Session 2026-12-04

- Q: What happens to an Active enrollment when its course is archived? → A: It stays Active. Course status changes never change enrollments. "My enrollments" shows each course's status, so the UI can mark finished courses.
- Q: Can a student withdraw from an archived course? → A: No. Withdraw returns 409 "Course is archived." Withdrawing from Draft or Published courses stays allowed.
- Q: Who can see the list of students enrolled in a course? → A: The course's teacher and admins. They see a paged roster with each student's ID, display name, email, enrollment status and dates, including Withdrawn enrollments.
- Q: Can a teacher or admin add or remove a student? → A: They can remove. The course's teacher or an admin can withdraw a student's Active enrollment. Enrolling stays self-service only.
- Q: Can a student removed by a teacher or admin enroll again by themselves? → A: No, not until the teacher or an admin lifts the block. The enrollment records that staff removed the student, and the student's enroll attempts return 409 until the block is lifted.
- Q: How do students learn that live sessions are recorded (013)? → A: The enroll step shows a notice that live sessions are recorded; enrolling means accepting it. No separate consent is stored. *(Flow modeling 2026-12-04.)*
- Q: Does a valid invitation (008) override a removal block? → A: Yes. Enrolling with a valid invitation skips the block, clears it, and marks the invitation Accepted in the same save. *(Flow modeling 2026-12-04.)*
- Q: Does the roster show student emails to teachers? → A: No. Only admins see emails. Teachers see display name and avatar. *(Flow modeling 2026-12-04.)*
- Q: Can staff see all of one student's enrollments? → A: Yes. Admins, and teachers for students linked to their courses, can list every enrollment of a student, in every course and status ([014](../014-user-profiles/spec.md)). *(Flow modeling 2026-12-04.)*

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Enroll in a course (Priority: P1)

A student enrolls in a published course. If they withdrew from it earlier, enrolling again
reactivates their previous enrollment instead of creating a second one.

**Why this priority**: Enrollment links students to courses. Anything a student does inside a course
later depends on it.

**Independent Test**: As a student, call `POST /api/courses/{publishedCourseId}/enrollments`. The
response is 201 with an Active enrollment for that student and `Location: /api/courses/{id}/enrollments/me`.

**Acceptance Scenarios**:

1. **Given** a Student and a Published course, **When** they enroll, **Then** an Active enrollment is created with `enrolledAt` set to now (201).
2. **Given** a Student who withdrew from that course, **When** they enroll again, **Then** the same enrollment record becomes Active, `enrolledAt` is set to now, and `withdrawnAt` is cleared (201).
3. **Given** a Student already actively enrolled, **When** they enroll again, **Then** 409 "Already enrolled."
4. **Given** a Draft or Archived course, **When** a Student enrolls, **Then** 409 "Course is not available for enrollment."
5. **Given** a course ID that doesn't exist, **When** a Student enrolls, **Then** 404.
6. **Given** a Teacher or Admin, **When** they try to enroll, **Then** 403.
6a. **Given** a Student whose enrollment was removed by their teacher or an admin and whose block hasn't been lifted, **When** they enroll again, **Then** 409 "You were removed from this course." *(Clarified 2026-12-04; done 2026-12-05.)*
7. **Given** two enrollment requests for the same student and course at the same moment, **When** both reach the database, **Then** one succeeds and the other returns 409 "Already enrolled". The unique index enforces this.

---

### User Story 2 - Withdraw from a course (Priority: P1)

A student leaves a course they're enrolled in. The record is kept and marked Withdrawn.

**Why this priority**: Students need a way out, and withdrawing is the opposite of enrolling.

**Independent Test**: Enroll, then call `DELETE /api/courses/{id}/enrollments`. The response is 204,
and the enrollment now shows as Withdrawn with a `withdrawnAt` date.

**Acceptance Scenarios**:

1. **Given** a Student with an Active enrollment, **When** they withdraw, **Then** it becomes Withdrawn with `withdrawnAt` set to now (204).
2. **Given** a Student whose enrollment is already Withdrawn, **When** they withdraw again, **Then** 409 "Enrollment already withdrawn."
3. **Given** a Student with no enrollment in that course, **When** they withdraw, **Then** 404.
4. **Given** a Teacher or Admin, **When** they call withdraw, **Then** 403.
5. **Given** an Active enrollment in an Archived course, **When** the student withdraws, **Then** 409 "Course is archived." and the enrollment stays Active. Withdrawing from a Draft or Published course is allowed. *(Clarified 2026-12-04; done 2026-12-05.)*

---

### User Story 3 - See my enrollments (Priority: P2)

A student sees a paged list of their enrollments, both active and withdrawn, with each course's
title and description.

**Why this priority**: This is how a student finds their courses. Today only the API provides it.

**Independent Test**: As a student with enrollments, call `GET /api/me/enrollments`. The response is
200 with the items, newest enrollment first, and paging totals.

**Acceptance Scenarios**:

1. **Given** a Student with enrollments, **When** they request their list, **Then** both Active and Withdrawn enrollments are returned, newest `enrolledAt` first, with course title, description and `courseStatus`.
2. **Given** a Withdrawn enrollment, **When** listed, **Then** it includes `withdrawnAt`.
3. **Given** a Student with no enrollments, **When** they request the list, **Then** an empty list with `totalCount` 0.
4. **Given** a Teacher or Admin, **When** they call the endpoint, **Then** 403.
5. **Given** a page number below 1 or a page size outside 1–100, **When** requested, **Then** validation fails (400). The default page size is 20.
6. **Given** a Student, **When** they request `GET /api/courses/{id}/enrollments/me`, **Then** 200 with their enrollment in that course in any status, or 404 if they never enrolled. Teachers and admins get 403. *(Added 2026-12-05 as the enroll response's `Location`.)*

---

### User Story 4 - See and manage a course's students (Priority: P2) *(clarified 2026-12-04; built 2026-12-05 without avatars, see Gap 13)*

The course's teacher or an admin sees who is enrolled in the course, and can remove a student.

**Why this priority**: A teacher needs to know who is in their class.

**Independent Test**: As the owning teacher, request the course's roster. The response is 200 with a
paged list of the students and their enrollment status.

**Acceptance Scenarios**:

1. **Given** the owning Teacher or an Admin, **When** they request a course's roster, **Then** 200 with a paged list of `studentId`, `displayName`, `email` (Admins only; `null` for teachers), `status`, `enrolledAt`, `withdrawnAt` and `isBlocked` (removed by staff, FR-006c), including Withdrawn enrollments, Active first and then by display name. The course can be in any status.
2. **Given** another teacher or a Student, **When** they request the roster, **Then** 403.
3. **Given** a course ID that doesn't exist, **Then** 404. **Given** a course with no enrollments, **Then** an empty list.
4. **Given** the owning Teacher or an Admin and a student's Active enrollment, **When** they remove the student, **Then** the enrollment becomes Withdrawn with `withdrawnAt` set to now (204). The same rules as a student's own withdrawal apply: an already Withdrawn enrollment returns 409, and an Archived course returns 409.
4a. **Given** a removed student, **When** the owning Teacher or an Admin lifts the block, **Then** the enrollment stays Withdrawn, but the student can enroll again by themselves (204). Lifting the block on an enrollment that isn't blocked returns 409. The roster shows whether each Withdrawn enrollment is blocked.
5. **Given** another teacher or a Student, **When** they try to remove someone else's enrollment or lift a block, **Then** 403. Teachers and admins can't enroll students; only students enroll themselves.

---

### Edge Cases

- A student can only ever have **one enrollment record per course**. Enrolling again reuses it.
- A student removed by their teacher or an admin can't enroll again until staff lift the block (FR-006c). A student who withdrew by themselves can enroll again at any time while the course is Published.
- After re-enrolling, `enrolledAt` shows the *latest* enrollment date. The original date is lost (Gap 4).
- Enrollments stay Active when their course is later unpublished, archived or restored. This is intended (clarified 2026-12-04). An Active enrollment keeps giving the student read-only access to the course in any status (001 FR-009).
- A student MUST NOT be able to withdraw from an Archived course (FR-006a), because the enrollment is their record of a finished course. Staff can't remove students from it either. If an admin restores the course (001), withdrawing works again.
- The "my enrollments" list includes enrollments in courses that are no longer Published.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Only users with the Student role MUST be able to enroll, withdraw themselves, or list their own enrollments. The one exception is FR-006b.
- **FR-001a**: The enroll step in the frontend MUST tell the student that live sessions are recorded ([013](../013-session-recordings/spec.md)). Enrolling counts as accepting it. *(Flow modeling 2026-12-04; frontend not built yet, see Gap 7.)*
- **FR-006b**: The owning Teacher and Admins MUST be able to withdraw a student's Active enrollment in that course. FR-006 and FR-006a apply. Nobody but the student can enroll them. *(Clarified 2026-12-04; done 2026-12-05.)*
- **FR-006c**: An enrollment withdrawn by staff (FR-006b) MUST be marked as removed. While it's marked, the student's own enroll attempts MUST return 409. The owning Teacher or an Admin MUST be able to clear the mark, and the student can then enroll again under the normal rules. A student's own withdrawal never sets the mark. *(Clarified 2026-12-04; done 2026-12-05.)*
- **FR-006d**: Enrolling with a valid invitation ([008](../008-course-invitations/spec.md)) MUST skip the FR-006c block, clear it, and mark the invitation Accepted, all in the same save. An email invitation MUST only be used by an account with the invited email. *(Flow modeling 2026-12-04; not implemented yet, see Gap 12.)*
- **FR-002**: Students MUST be able to enroll only in Published courses.
- **FR-003**: The system MUST keep at most one enrollment record per (course, student). The database enforces this with a unique index.
- **FR-004**: Enrolling while an Active enrollment exists MUST be rejected with 409. This applies even when two requests arrive at the same moment.
- **FR-005**: Enrolling while a Withdrawn enrollment exists MUST reactivate that record.
- **FR-006**: Withdrawing MUST be possible only from Active, and MUST record `withdrawnAt`.
- **FR-006a**: Withdrawing MUST be refused (409 "Course is archived.") when the course is Archived. *(Clarified 2026-12-04; done 2026-12-05.)*
- **FR-007**: Enrollments MUST NOT be deleted. Withdrawing replaces deletion.
- **FR-008**: A student MUST only ever see and change their own enrollments. The student ID always comes from the signed-in user, never from the request.
- **FR-009**: The "my enrollments" list MUST be paged (page ≥ 1, page size 1–100, default 20), ordered by `enrolledAt` descending then ID, and include course title and description.
- **FR-009a**: Each "my enrollments" item MUST include the course's current status (`courseStatus`), so finished (Archived) courses can be shown differently. *(Clarified 2026-12-04; done 2026-12-05.)*
- **FR-009b**: Changing a course's status (publish, unpublish, archive, restore) MUST NOT change its enrollments.
- **FR-009c**: The owning Teacher and Admins MUST be able to read a paged roster of a course's enrollments (Active and Withdrawn) with each student's ID, display name, avatar, status, `enrolledAt` and `withdrawnAt`. Only Admins also get each student's email ([014](../014-user-profiles/spec.md) FR-005). Everyone else gets 403. *(Clarified 2026-12-04; built 2026-12-05 except the avatar, which waits on 014, see Gap 13.)*
- **FR-009d**: Admins, and Teachers for a student who is or was enrolled in one of their courses, MUST be able to read a paged list of all of that student's enrollments in every course and status, with course title, course status, enrollment status and dates. Anyone else gets 404. *(Flow modeling 2026-12-04; done 2026-12-05. An Admin asking about an unknown ID gets an empty list.)*
- **FR-010**: Status conflicts MUST return 409 with a ProblemDetails body.
- **FR-011**: All times MUST come from server UTC time (`TimeProvider`).

### Key Entities

- **Enrollment** (`Domain/Entities/Enrollment.cs`): ID, CourseId, StudentId (an `ApplicationUser`),
  Status, EnrolledAt, WithdrawnAt (optional), RemovedBy (optional: the teacher or admin who removed the
  student). Navigates to **Course**. Methods: `Create`, `Withdraw`, `Reactivate` (refuses while
  blocked), `RemoveByStaff`, `LiftRemovalBlock`; `IsBlocked` is `RemovedBy != null` (FR-006c).
- **EnrollmentStatus** (enum): `Active = 1`, `Withdrawn = 2`.
- **EnrollmentWithCourse** (Application read model): an enrollment plus the course title,
  description and status, used by "my enrollments" and a student's enrollments.
- **CourseRosterEntry** (Application read model): student ID, display name, email, enrollment status,
  dates and `IsBlocked`, joined from Identity for the roster.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| Enroll | ❌ (403) | ❌ (403) | ✅ | for self only; course must be Published |
| Withdraw | ❌ (403) | ❌ (403) | ✅ | own enrollment only |
| List my enrollments | ❌ (403) | ❌ (403) | ✅ | own only |
| My enrollment in one course | ❌ (403) | ❌ (403) | ✅ | own only |
| Remove a student / lift the block | ✅ any course | ✅ own course | ❌ (403) | remove: Active enrollments only, not on Archived courses; lift: blocked enrollments only |
| See a course's students (roster) | ✅ any course, with emails | ✅ own course, no emails | ❌ (403) | any course status |
| List one student's enrollments | ✅ any student | ✅ students linked to their courses | ❌ (404) | other teachers also get 404 |

The student endpoints and "a student's enrollments" use the `AuthenticatedUser` policy, with the role
rules inside the handlers. Remove, lift and the roster use `TeacherOrAdmin`, and the handlers check
course ownership.

## Business Rules & State Transitions

```text
   enroll (course Published)
            │
            ▼
         Active ──── withdraw ────► Withdrawn
            ▲                          │
            └── enroll again ──────────┘
                (course Published; same record, enrolledAt reset)
```

- **BR-001**: Enrolling needs the course to be Published, or 409 `CourseNotAvailable`.
- **BR-002**: Enrolling while Active returns 409 `AlreadyEnrolled`.
- **BR-003**: Withdrawing while Withdrawn returns 409 `AlreadyWithdrawn`.
- **BR-003a**: Withdrawing from an Archived course returns 409 `CourseArchived`. Staff removal follows the same rule.
- **BR-003b**: Enrolling while the enrollment is blocked returns 409 `RemovedByStaff`. Lifting a block that isn't there returns 409 `NotBlocked`.
- **BR-004**: These rules are checked in the handlers. The entity also throws
  `InvalidOperationException` if they're broken.
- **BR-005**: Concurrent duplicates are caught by the database. `SaveChangesAsync` turns a
  unique-constraint violation on `IX_Enrollments_CourseId_StudentId` into a
  `DuplicateEnrollmentException`, and the handler returns `AlreadyEnrolled`.

## API Surface

| Operation | Route | Policy | Success | Failures |
|-----------|-------|--------|---------|----------|
| Enroll | `POST /api/courses/{id:guid}/enrollments` | AuthenticatedUser | 201 + enrollment, `Location: /api/courses/{id}/enrollments/me` | 400, 403, 404, 409 (not available; already enrolled; removed by staff) |
| My enrollment in a course | `GET /api/courses/{id:guid}/enrollments/me` | AuthenticatedUser | 200 + enrollment | 403, 404 |
| Withdraw | `DELETE /api/courses/{id:guid}/enrollments` | AuthenticatedUser | 204 | 400, 403, 404, 409 (already withdrawn; course archived) |
| My enrollments | `GET /api/me/enrollments?pageNumber&pageSize` | AuthenticatedUser | 200 paged | 400, 403 |
| Remove a student | `DELETE /api/courses/{id:guid}/enrollments/{studentId:guid}` | TeacherOrAdmin | 204 | 400, 403, 404 (course or enrollment), 409 (already withdrawn; course archived) |
| Lift a removal block | `POST /api/courses/{id:guid}/enrollments/{studentId:guid}/unblock` | TeacherOrAdmin | 204 | 400, 403, 404, 409 (not blocked) |
| Course roster | `GET /api/courses/{id:guid}/enrollments?pageNumber&pageSize` | TeacherOrAdmin | 200 paged | 400, 403, 404 |
| A student's enrollments | `GET /api/users/{id:guid}/enrollments?pageNumber&pageSize` | AuthenticatedUser | 200 paged | 400, 404 |

Every 409 is a ProblemDetails body with a title and detail (FR-010).

- **Enrollment** (enroll and "my enrollment in a course"): `id`, `courseId`, `studentId`, `status`,
  `enrolledAt`, `withdrawnAt`.
- **List item** ("my enrollments" and "a student's enrollments"): `id`, `courseId`, `status`,
  `enrolledAt`, `withdrawnAt`, `courseTitle`, `courseDescription`, `courseStatus`.
- **Roster item**: `studentId`, `displayName`, `email` (Admins only), `status`, `enrolledAt`,
  `withdrawnAt`, `isBlocked`.
- Paging fields on every list: `items`, `totalCount`, `pageNumber`, `pageSize`, `totalPages`.
- No frontend code calls these endpoints yet, so the new fields and routes need no frontend change.
  006 and 007 will build on this contract.

## Data & Migrations

- **Table**: `Enrollments`, created by `20261201120402_AddEnrollments`. A leftover shadow
  `CourseId1` column and foreign key were removed by `20261201210458_FixEnrollmentCourseRelationship`.
  `20261205003542_AddEnrollmentRemovedBy` added `RemovedBy` (`uuid`, nullable, no foreign key: it is
  audit data, and Identity users aren't deleted).
- **Columns**: `Status` (stored as an integer), `EnrolledAt` (required) and `WithdrawnAt` (optional),
  both `timestamp with time zone`.
- **Foreign keys**: `CourseId` → `Courses` and `StudentId` → `AspNetUsers`, both with delete
  restricted.
- **Indexes**: `IX_Enrollments_CourseId_StudentId` (unique), `IX_Enrollments_StudentId`,
  `IX_Enrollments_CourseId`.
- **Retention**: rows are never deleted.

## Frontend Experience

**Not implemented.** No page, hook or API module calls the enrollment endpoints. The dashboard
shows an "Enrolled Courses" tile whose value is a hard-coded `'8'` in `DashboardPage.tsx`.
Translation keys that mention enrollments (`dashboard.enrolledCourses`,
`dashboard.emptyCoursesDescription`) exist, but no enrollment feature uses them yet.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A student can never hold two enrollment records for the same course, even under concurrent requests. Covered by handler tests and by `EnrollmentRepositoryTests` against PostgreSQL.
- **SC-002**: Every allowed change in the status diagram succeeds, and every forbidden one returns 409. Covered by domain and handler tests.
- **SC-003**: Non-students get 403 on enroll, withdraw, "my enrollments" and "my enrollment in a course". Covered by handler and endpoint tests.
- **SC-004**: A student's list contains only their own enrollments, newest first.

## Assumptions

- Only students take part in courses. Teachers and admins are not enrolled participants.
- Resetting `enrolledAt` when re-enrolling is assumed to be intentional, because a test checks the record keeps its identity (`Reactivate_ShouldPreserveEnrollmentIdentity`). Nothing documents whether the old date should be kept.
- Course status is checked when enrolling (must be Published) and when withdrawing (must not be Archived, clarified 2026-12-04), but not when listing.

## Known Gaps

Gaps 1–12 were found while migrating (2026-12-04). Gap 13 was found while closing them. Numbers are
kept stable so tasks and commits can refer to them.

### Open

4. **Re-enrolling loses history.** `Reactivate` overwrites `EnrolledAt`, so the first enrollment date
   and earlier withdrawals are lost. Needs a product decision (T031).
7. **No frontend.** There's no enroll or withdraw action and no "My courses" page, and the
   dashboard's "Enrolled Courses" number is hard-coded (T033).
12. **Enrolling ignores invitations.** FR-006d needs an optional invitation token on enroll, which
    depends on 008's `CourseInvitation` (T037).
13. **The roster has no avatars.** FR-009c lists an avatar, but there is no avatar field until 014.
    Add it to `CourseRosterEntry` and the roster response when 014 lands.

### Resolved (2026-12-05)

| Gap | What it was | Fixed by |
|-----|-------------|----------|
| 1 | `GetMyEnrollments` threw `UnauthorizedAccessException` | `GetMyEnrollmentsError.Forbidden` result; no try/catch in the endpoint (T026) |
| 2 | The endpoint calculated `totalPages` | `GetMyEnrollmentsResult.TotalPages` (T027) |
| 3 | Enroll returned 201 without `Location` | `Location: /api/courses/{id}/enrollments/me` and the new endpoint behind it (T028) |
| 5 | No `courseStatus`; withdrawing from Archived courses was allowed | `courseStatus` on list items; 409 `CourseArchived` on withdraw (T030) |
| 6 | No roster | `GET /api/courses/{id:guid}/enrollments`; avatars still open, see Gap 13 (T032) |
| 8 | One 409 untested at endpoint level | Was already covered by a Theory with one case per 409 (T029) |
| 9 | No PostgreSQL test for the unique index | `EnrollmentRepositoryTests` (T034) |
| 10 | Staff couldn't remove students | `RemovedBy` column, remove and unblock endpoints, `RemovedByStaff` on enroll (T035) |
| 11 | No enrollments-by-student query | `GET /api/users/{id:guid}/enrollments` (T036) |

> The student enroll button and "My courses" (Gap 7) are now covered by
> [006-public-course-catalog](../006-public-course-catalog/spec.md) and [007](../007-course-management-ui/spec.md)'s student view.
