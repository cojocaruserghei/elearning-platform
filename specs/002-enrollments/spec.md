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

### Edge Cases

- A student can only ever have **one enrollment record per course**. Enrolling again reuses it.
- After re-enrolling, `enrolledAt` shows the *latest* enrollment date. The original date is lost (Gap 4).
- Enrollments stay Active when their course is later unpublished or archived. Nothing updates them (Gap 5).
- A student can withdraw from a course that has since been archived. There is no course-status check on withdrawing.
- The "my enrollments" list includes enrollments in courses that are no longer Published.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Only users with the Student role MUST be able to enroll, withdraw, or list their own enrollments.
- **FR-002**: Students MUST be able to enroll only in Published courses.
- **FR-003**: The system MUST keep at most one enrollment record per (course, student). The database enforces this with a unique index.
- **FR-004**: Enrolling while an Active enrollment exists MUST be rejected with 409. This applies even when two requests arrive at the same moment.
- **FR-005**: Enrolling while a Withdrawn enrollment exists MUST reactivate that record.
- **FR-006**: Withdrawing MUST be possible only from Active, and MUST record `withdrawnAt`.
- **FR-007**: Enrollments MUST NOT be deleted. Withdrawing replaces deletion.
- **FR-008**: A student MUST only ever see and change their own enrollments. The student ID always comes from the signed-in user, never from the request.
- **FR-009**: The "my enrollments" list MUST be paged (page ≥ 1, page size 1–100, default 20), ordered by `enrolledAt` descending then ID, and include course title and description.
- **FR-010**: Status conflicts MUST return 409 with a ProblemDetails body.
- **FR-011**: All times MUST come from server UTC time (`TimeProvider`).

### Key Entities

- **Enrollment** (`Domain/Entities/Enrollment.cs`): ID, CourseId, StudentId (an `ApplicationUser`),
  Status, EnrolledAt, WithdrawnAt (optional). Navigates to **Course**. Methods: `Create`, `Withdraw`,
  `Reactivate`.
- **EnrollmentStatus** (enum): `Active = 1`, `Withdrawn = 2`.
- **EnrollmentWithCourse** (Application read model): an enrollment plus the course title and
  description, used by the list.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| Enroll | ❌ (403) | ❌ (403) | ✅ | for self only; course must be Published |
| Withdraw | ❌ (403) | ❌ (403) | ✅ | own enrollment only |
| List my enrollments | ❌ (403) | ❌ (403) | ✅ | own only |
| See a course's students | — | — | — | **not implemented** (Gap 6) |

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
- **BR-004**: These rules are checked in the handlers. The entity also throws
  `InvalidOperationException` if they're broken.
- **BR-005**: Concurrent duplicates are caught by the database. `SaveChangesAsync` turns a
  unique-constraint violation on `IX_Enrollments_CourseId_StudentId` into a
  `DuplicateEnrollmentException`, and the handler returns `AlreadyEnrolled`.

## API Surface

| Operation | Route | Policy | Success | Failures |
|-----------|-------|--------|---------|----------|
| Enroll | `POST /api/courses/{id}/enrollments` | AuthenticatedUser | 201 + enrollment | 400, 403, 404, 409 (two kinds) |
| Withdraw | `DELETE /api/courses/{id}/enrollments` | AuthenticatedUser | 204 | 400, 403, 404, 409 |
| My enrollments | `GET /api/me/enrollments?pageNumber&pageSize` | AuthenticatedUser | 200 paged | 400, 403 |

- **Enroll response**: `id`, `courseId`, `studentId`, `status`, `enrolledAt`.
- **List item**: `id`, `courseId`, `status`, `enrolledAt`, `withdrawnAt`, `courseTitle`,
  `courseDescription`. Paging fields: `totalCount`, `pageNumber`, `pageSize`, `totalPages`.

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
- Course visibility (Published) is checked only when enrolling, not when withdrawing or listing.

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
5. **Nothing defines what happens to enrollments when a course changes status.** Unpublishing or
   archiving a course leaves its enrollments Active, and students can still withdraw from archived
   courses.
6. **No roster.** Teachers and admins can't list the students enrolled in a course.
7. **No frontend.** There's no enroll or withdraw action and no "My courses" page, and the
   dashboard's "Enrolled Courses" number is hard-coded.
8. **Endpoint tests miss one conflict.** `EnrollStudentEndpointTests` has one test for 409, but the
   endpoint has two different 409 responses (`CourseNotAvailable`, `AlreadyEnrolled`).
9. **No integration test** covers the unique index and the concurrent-duplicate path against
   PostgreSQL. The handler test fakes the exception.
