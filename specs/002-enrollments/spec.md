# Feature Specification: Enrollments

**Feature Branch**: `feature/course_enroll` (historical; merged into `main`)

**Created**: 2026-12-04

**Status**: migrated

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
response is 201 with an Active enrollment for that student.

**Acceptance Scenarios**:

1. **Given** a Student and a Published course, **When** they enroll, **Then** an Active enrollment is created with `enrolledAt` set to now (201).
2. **Given** a Student who withdrew from that course, **When** they enroll again, **Then** the same enrollment record becomes Active, `enrolledAt` is set to now, and `withdrawnAt` is cleared (201).
3. **Given** a Student already actively enrolled, **When** they enroll again, **Then** 409 "Already enrolled."
4. **Given** a Draft or Archived course, **When** a Student enrolls, **Then** 409 "Course is not available for enrollment."
5. **Given** a course ID that doesn't exist, **When** a Student enrolls, **Then** 404.
6. **Given** a Teacher or Admin, **When** they try to enroll, **Then** 403.
6a. **Given** a Student whose enrollment was removed by their teacher or an admin and whose block hasn't been lifted, **When** they enroll again, **Then** 409 "You were removed from this course." *(Clarified 2026-12-04; not implemented yet, see Gap 10.)*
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
5. **Given** an Active enrollment in an Archived course, **When** the student withdraws, **Then** 409 "Course is archived." and the enrollment stays Active. Withdrawing from a Draft or Published course is allowed. *(Clarified 2026-12-04; today this is allowed, see Gap 5.)*

---

### User Story 3 - See my enrollments (Priority: P2)

A student sees a paged list of their enrollments, both active and withdrawn, with each course's
title and description.

**Why this priority**: This is how a student finds their courses. Today only the API provides it.

**Independent Test**: As a student with enrollments, call `GET /api/me/enrollments`. The response is
200 with the items, newest enrollment first, and paging totals.

**Acceptance Scenarios**:

1. **Given** a Student with enrollments, **When** they request their list, **Then** both Active and Withdrawn enrollments are returned, newest `enrolledAt` first, with course title and description.
2. **Given** a Withdrawn enrollment, **When** listed, **Then** it includes `withdrawnAt`.
3. **Given** a Student with no enrollments, **When** they request the list, **Then** an empty list with `totalCount` 0.
4. **Given** a Teacher or Admin, **When** they call the endpoint, **Then** 403.
5. **Given** a page number below 1 or a page size outside 1–100, **When** requested, **Then** validation fails (400). The default page size is 20.

---

### User Story 4 - See and manage a course's students (Priority: P2) *(clarified 2026-12-04; not implemented)*

The course's teacher or an admin sees who is enrolled in the course, and can remove a student.

**Why this priority**: A teacher needs to know who is in their class.

**Independent Test**: As the owning teacher, request the course's roster. The response is 200 with a
paged list of the students and their enrollment status.

**Acceptance Scenarios**:

1. **Given** the owning Teacher or an Admin, **When** they request a course's roster, **Then** 200 with a paged list of `studentId`, `displayName`, `email`, `status`, `enrolledAt`, `withdrawnAt` and `isBlocked` (removed by staff, FR-006c), including Withdrawn enrollments. The course can be in any status.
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
- A student MUST NOT be able to withdraw from an Archived course (FR-006a), because the enrollment is their record of a finished course. Today there is no course-status check on withdrawing. If an admin restores the course (001), withdrawing works again.
- The "my enrollments" list includes enrollments in courses that are no longer Published.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Only users with the Student role MUST be able to enroll, withdraw themselves, or list their own enrollments. The one exception is FR-006b.
- **FR-001a**: The enroll step in the frontend MUST tell the student that live sessions are recorded ([013](../013-session-recordings/spec.md)). Enrolling counts as accepting it. *(Flow modeling 2026-12-04; frontend not built yet, see Gap 7.)*
- **FR-006b**: The owning Teacher and Admins MUST be able to withdraw a student's Active enrollment in that course. FR-006 and FR-006a apply. Nobody but the student can enroll them. *(Clarified 2026-12-04; not implemented yet, see Gap 10.)*
- **FR-006c**: An enrollment withdrawn by staff (FR-006b) MUST be marked as removed. While it's marked, the student's own enroll attempts MUST return 409. The owning Teacher or an Admin MUST be able to clear the mark, and the student can then enroll again under the normal rules. A student's own withdrawal never sets the mark. *(Clarified 2026-12-04; not implemented yet, see Gap 10.)*
- **FR-006d**: Enrolling with a valid invitation ([008](../008-course-invitations/spec.md)) MUST skip the FR-006c block, clear it, and mark the invitation Accepted, all in the same save. An email invitation MUST only be used by an account with the invited email. *(Flow modeling 2026-12-04; not implemented yet, see Gap 12.)*
- **FR-002**: Students MUST be able to enroll only in Published courses.
- **FR-003**: The system MUST keep at most one enrollment record per (course, student). The database enforces this with a unique index.
- **FR-004**: Enrolling while an Active enrollment exists MUST be rejected with 409. This applies even when two requests arrive at the same moment.
- **FR-005**: Enrolling while a Withdrawn enrollment exists MUST reactivate that record.
- **FR-006**: Withdrawing MUST be possible only from Active, and MUST record `withdrawnAt`.
- **FR-006a**: Withdrawing MUST be refused (409 "Course is archived.") when the course is Archived. *(Clarified 2026-12-04; not implemented yet, see Gap 5.)*
- **FR-007**: Enrollments MUST NOT be deleted. Withdrawing replaces deletion.
- **FR-008**: A student MUST only ever see and change their own enrollments. The student ID always comes from the signed-in user, never from the request.
- **FR-009**: The "my enrollments" list MUST be paged (page ≥ 1, page size 1–100, default 20), ordered by `enrolledAt` descending then ID, and include course title and description.
- **FR-009a**: Each "my enrollments" item MUST include the course's current status (`courseStatus`), so finished (Archived) courses can be shown differently. *(Clarified 2026-12-04; not implemented yet, see Gap 5.)*
- **FR-009b**: Changing a course's status (publish, unpublish, archive, restore) MUST NOT change its enrollments.
- **FR-009c**: The owning Teacher and Admins MUST be able to read a paged roster of a course's enrollments (Active and Withdrawn) with each student's ID, display name, avatar, status, `enrolledAt` and `withdrawnAt`. Only Admins also get each student's email ([014](../014-user-profiles/spec.md) FR-005). Everyone else gets 403. *(Clarified 2026-12-04; not implemented yet, see Gap 6.)*
- **FR-009d**: Admins, and Teachers for a student who is or was enrolled in one of their courses, MUST be able to read a paged list of all of that student's enrollments in every course and status, with course title, course status, enrollment status and dates. Anyone else gets 404. *(Flow modeling 2026-12-04; not implemented yet, see Gap 11.)*
- **FR-010**: Status conflicts MUST return 409 with a ProblemDetails body.
- **FR-011**: All times MUST come from server UTC time (`TimeProvider`).

### Key Entities

- **Enrollment** (`Domain/Entities/Enrollment.cs`): ID, CourseId, StudentId (an `ApplicationUser`),
  Status, EnrolledAt, WithdrawnAt (optional). Navigates to **Course**. Methods: `Create`, `Withdraw`,
  `Reactivate`. *Clarified, not built:* a flag (or the remover's ID) that marks a removal by staff
  and blocks the student from enrolling again by themselves until it is cleared (FR-006c). This
  needs a migration.
- **EnrollmentStatus** (enum): `Active = 1`, `Withdrawn = 2`.
- **EnrollmentWithCourse** (Application read model): an enrollment plus the course title and
  description, used by the list.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| Enroll | ❌ (403) | ❌ (403) | ✅ | for self only; course must be Published |
| Withdraw | ❌ (403) | ❌ (403) | ✅ | own enrollment only |
| List my enrollments | ❌ (403) | ❌ (403) | ✅ | own only |
| Remove a student / lift the block | ✅ any course | ✅ own course | ❌ (403) | Active enrollments only; not on Archived courses; clarified 2026-12-04, **not implemented** (Gap 10) |
| See a course's students (roster) | ✅ any course | ✅ own course | ❌ (403) | clarified 2026-12-04; **not implemented** (Gap 6) |

All three endpoints use the `AuthenticatedUser` policy. The Student-only rule is enforced inside the
handlers.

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
- **BR-003a**: Withdrawing from an Archived course returns 409 `CourseArchived` (clarified, not built).
- **BR-004**: These rules are checked in the handlers. The entity also throws
  `InvalidOperationException` if they're broken.
- **BR-005**: Concurrent duplicates are caught by the database. `SaveChangesAsync` turns a
  unique-constraint violation on `IX_Enrollments_CourseId_StudentId` into a
  `DuplicateEnrollmentException`, and the handler returns `AlreadyEnrolled`.

## API Surface

| Operation | Route | Policy | Success | Failures |
|-----------|-------|--------|---------|----------|
| Enroll | `POST /api/courses/{id}/enrollments` | AuthenticatedUser | 201 + enrollment | 400, 403, 404, 409 (two kinds) |
| Withdraw | `DELETE /api/courses/{id}/enrollments` | AuthenticatedUser | 204 | 400, 403, 404, 409 (already withdrawn; course archived, clarified) |
| My enrollments | `GET /api/me/enrollments?pageNumber&pageSize` | AuthenticatedUser | 200 paged | 400, 403 |
| Remove a student *(clarified, not built; route to be fixed in the plan)* | e.g. `DELETE /api/courses/{id}/enrollments/{studentId}` | TeacherOrAdmin | 204 | 403, 404, 409 |
| Lift a removal block *(clarified, not built; route to be fixed in the plan)* | e.g. `POST /api/courses/{id}/enrollments/{studentId}/unblock` | TeacherOrAdmin | 204 | 403, 404, 409 not blocked |
| Course roster *(clarified, not built; route to be fixed in the plan)* | e.g. `GET /api/courses/{id}/enrollments?pageNumber&pageSize` | TeacherOrAdmin | 200 paged | 400, 403, 404 |

- **Enroll response**: `id`, `courseId`, `studentId`, `status`, `enrolledAt`.
- **List item**: `id`, `courseId`, `status`, `enrolledAt`, `withdrawnAt`, `courseTitle`,
  `courseDescription`, and `courseStatus` (FR-009a; clarified, not built yet). Paging fields: `totalCount`, `pageNumber`, `pageSize`, `totalPages`.

## Data & Migrations

- **Table**: `Enrollments`, created by `20261201120402_AddEnrollments`. A leftover shadow
  `CourseId1` column and foreign key were removed by `20261201210458_FixEnrollmentCourseRelationship`.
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

- **SC-001**: A student can never hold two enrollment records for the same course, even under concurrent requests. Covered by handler tests; the database part is covered by no test (Gap 9).
- **SC-002**: Every allowed change in the status diagram succeeds, and every forbidden one returns 409. Covered by domain and handler tests.
- **SC-003**: Non-students get 403 on all three operations. Covered by handler and endpoint tests.
- **SC-004**: A student's list contains only their own enrollments, newest first.

## Assumptions

- Only students take part in courses. Teachers and admins are not enrolled participants.
- Resetting `enrolledAt` when re-enrolling is assumed to be intentional, because a test checks the record keeps its identity (`Reactivate_ShouldPreserveEnrollmentIdentity`). Nothing documents whether the old date should be kept.
- Course status is checked when enrolling (must be Published) and when withdrawing (must not be Archived, clarified 2026-12-04), but not when listing.

## Known Gaps

1. **`GetMyEnrollments` throws instead of returning a result.** The handler throws
   `UnauthorizedAccessException` for non-students, and the endpoint catches it to return 403. The
   other use cases return `Result.Failure`, as constitution III requires.
2. **Paging is done differently from Courses.** `GetMyEnrollmentsResult` has no `TotalPages`, so the
   endpoint calculates it. `GetCoursesResult` calculates it in the result.
3. **The enroll response is built by hand.** It returns 201 without a `Location` header, by setting
   the status and writing JSON directly instead of using `Send.CreatedAtAsync`. There is no endpoint
   to get a single enrollment that a `Location` could point to.
4. **Re-enrolling loses history.** `Reactivate` overwrites `EnrolledAt`, so the first enrollment date
   and earlier withdrawals are lost.
5. **Course status in the enrollment list.** Enrollments staying Active when a course changes status
   is intended (FR-009b). But the list doesn't show the course's status (FR-009a), so a student can't
   tell a finished course from a running one. Students can also still withdraw from archived
   courses, which FR-006a forbids.
6. **No roster.** FR-009c requires the owning teacher and admins to see a course's students, with
   display names and emails from Identity (005). Today nobody can.
7. **No frontend.** There's no enroll or withdraw action and no "My courses" page, and the
   dashboard's "Enrolled Courses" number is hard-coded.
8. **Endpoint tests miss one conflict.** `EnrollStudentEndpointTests` has one test for 409, but the
   endpoint has two different 409 responses (`CourseNotAvailable`, `AlreadyEnrolled`).
9. **No integration test** covers the unique index and the concurrent-duplicate path against
   PostgreSQL. The handler test fakes the exception.
10. **Teachers and admins can't remove students.** FR-006b and FR-006c require removing a student,
    blocking them from enrolling again, and lifting the block. This needs a new field on
    `Enrollments` (migration), two endpoints, and a new 409 error on enroll. 004 has a similar open
    question about participants removed from a live classroom (004 T038).
11. **No enrollments-by-student query.** FR-009d needs a paged list of one student's enrollments
    for the profile page (014). Only "my enrollments" exists.
12. **Enrolling ignores invitations.** FR-006d needs an optional invitation token on enroll, which
    depends on 008.

> The student enroll button and "My courses" (Gap 7) are now covered by
> [006-public-course-catalog](../006-public-course-catalog/spec.md) and [007](../007-course-management-ui/spec.md)'s student view.
