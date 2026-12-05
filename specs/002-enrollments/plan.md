# Implementation Plan: Enrollments

**Branch**: `feature/course_enroll` (historical) | **Date**: 2026-12-04 | **Spec**: [spec.md](./spec.md)

**Input**: Reverse-engineered from the existing implementation. **Status: migrated; gap work done 2026-12-05** (T026–T030, T032, T034–T036).

## Summary

Students enroll in Published courses, withdraw, and list their own enrollments. Each (course,
student) pair has a single `Enrollment` record that moves between Active and Withdrawn. Duplicates
are prevented twice: the handler checks first, and a unique database index catches concurrent
requests. `SaveChangesAsync` turns that index violation into a domain exception. The feature is API
only; there is no frontend yet.

## Technical Context

**Language/Version**: C# on .NET 11

**Primary Dependencies**: FastEndpoints 9, MediatR 15, FluentValidation 12, EF Core 11 + Npgsql (`PostgresException` / `PostgresErrorCodes.UniqueViolation`)

**Storage**: PostgreSQL `Enrollments` table (migrations `20261201120402_AddEnrollments`, `20261201210458_FixEnrollmentCourseRelationship`)

**Testing**: xUnit + Moq, plus Testcontainers PostgreSQL. 16 unit test files with 123 tests (domain, 8 handlers, validators, 7 endpoints) and 1 integration file with 5 tests

**Target Platform**: Web API

**Project Type**: Web application (backend only for this feature)

**Layers touched**: Domain, Application, Infrastructure, Api

**Schema change**: Yes, 3 migrations (the third adds `RemovedBy`)

**Size**: 25 source files (~770 lines), 7 test files (~1,530 lines)

**Depends on**: `ICourseRepository` from [001-course-management](../001-course-management/plan.md)

## Constitution Check

Checked against `.specify/memory/constitution.md` v1.0.1:

- [x] **I. Layers**: `IEnrollmentRepository` and `DuplicateEnrollmentException` live in Application. Infrastructure implements the repository and translates the Postgres error.
- [x] **II. Domain**: sealed `Enrollment`, private setters, `Create`/`Withdraw`/`Reactivate`, time passed in.
- [x] **III. Use cases**: every command and query returns a result with an enum error. `GetMyEnrollmentsQueryHandler` no longer throws (Gap 1, fixed 2026-12-05).
- [x] **IV. Endpoints**: each `Error` value maps to 403, 404 or 409 with ProblemDetails. Enroll sets `Location` by hand, because `Send.CreatedAtAsync` needs `LinkGenerator`.
- [x] **V. Persistence**: `EnrollmentConfiguration` with a unique composite index; repository projects to `EnrollmentWithCourse`.
- [x] **VI. Tests**: every handler, validator and endpoint has tests, and the unique index, roster join and teacher link are tested against PostgreSQL.
- [ ] **VII. Frontend**: not built (Gap 7).
- [x] **VIII. Realtime**: not applicable.
- [x] **Quality gates**: pass (checked 2026-12-04).

## Project Structure

### Documentation (this feature)

```text
specs/002-enrollments/
├── spec.md
├── plan.md
└── tasks.md
```

### Source Code

```text
src/EducationPlatform.Domain/
├── Entities/Enrollment.cs                       # Create, Withdraw, Reactivate; Course navigation
└── Enums/EnrollmentStatus.cs

src/EducationPlatform.Application/Enrollments/
├── DTO/EnrollmentWithCourse.cs                  # read model for the lists (incl. course status)
├── DTO/CourseRosterEntry.cs                     # roster row joined from Identity
├── Exceptions/DuplicateEnrollmentException.cs
├── Interfaces/IEnrollmentRepository.cs          # + GetRosterAsync, IsStudentLinkedToTeacherAsync
└── UseCases/                                    # each: Command/Query, Handler, Validator, Result, Error
    ├── Commands/EnrollStudent/
    ├── Commands/WithdrawEnrollment/
    ├── Commands/RemoveStudentFromCourse/        # FR-006b/c
    ├── Commands/LiftEnrollmentBlock/            # FR-006c
    ├── Queries/GetMyEnrollments/
    ├── Queries/GetMyCourseEnrollment/           # target of the enroll Location header
    ├── Queries/GetCourseRoster/                 # FR-009c
    └── Queries/GetStudentEnrollments/           # FR-009d

src/EducationPlatform.Infrastructure/Persistence/
├── EducationPlatformDbContext.cs                # SaveChangesAsync: unique violation → DuplicateEnrollmentException
├── Configurations/EnrollmentConfiguration.cs
├── Repositories/EnrollmentRepository.cs
└── Migrations/20261201120402_AddEnrollments.cs, 20261201210458_FixEnrollmentCourseRelationship.cs,
    20261205003542_AddEnrollmentRemovedBy.cs

src/EducationPlatform.Api/Endpoints/Enrollments/
├── EnrollStudentEndpoint.cs                     # POST /api/courses/{id}/enrollments
├── GetMyCourseEnrollmentEndpoint.cs             # GET /api/courses/{id}/enrollments/me
├── WithdrawEnrollmentEndpoint.cs                # DELETE /api/courses/{id}/enrollments
├── GetMyEnrollmentsEndpoint.cs                  # GET /api/me/enrollments
├── RemoveStudentFromCourseEndpoint.cs           # DELETE /api/courses/{id}/enrollments/{studentId}
├── LiftEnrollmentBlockEndpoint.cs               # POST /api/courses/{id}/enrollments/{studentId}/unblock
├── GetCourseRosterEndpoint.cs                   # GET /api/courses/{id}/enrollments
├── GetStudentEnrollmentsEndpoint.cs             # GET /api/users/{id}/enrollments
├── EnrollmentConflicts.cs                       # shared 409 ProblemDetails
└── DTO/

tests/EducationPlatform.UnitTests/
├── Domain/Entities/EnrollmentTests.cs
├── Application/Enrollments/                     # 8 handler test files + paging validators
└── Api/Endpoints/Enrollments/                   # 7 endpoint test files

tests/EducationPlatform.IntegrationTests/Enrollments/EnrollmentRepositoryTests.cs   # PostgreSQL
```

**Structure Decision**: the standard four-layer structure. Enrollment routes sit under the course
resource (`/api/courses/{id}/enrollments`), and the student's own list is under `/api/me/`.

## Key Technical Decisions (as found)

1. **One record per (course, student).** Re-enrolling reactivates the existing row, so the unique
   index can stay unconditional.
2. **Duplicates are blocked twice.** The handler checks for an existing record first. If two requests
   race, the unique index rejects one, `SaveChangesAsync` maps the Postgres `23505` error on
   `IX_Enrollments_CourseId_StudentId` to `DuplicateEnrollmentException`, and the handler returns
   `AlreadyEnrolled`. Other unique violations become `UniqueConstraintViolationException`. This
   arrived in commit `b1ff1ac` ("concurrency fix").
3. **The student comes from the token.** Routes never take a student ID; the handlers use
   `ICurrentUser.UserId`.
4. **Role check in the handler, not by policy.** The endpoints use `AuthenticatedUser`, and the
   handlers require the `Student` role. Teachers and admins get 403 from the handler.
5. **Course status is checked when enrolling and withdrawing.** Enroll needs Published. Withdraw and staff
   removal refuse Archived, and listing ignores it. *(Withdraw changed 2026-12-05.)*
6. **The list is a database projection.** `GetByStudentAsync` selects `EnrollmentWithCourse`
   directly, avoiding a separate course lookup per row.
7. **Withdraw returns 204, enroll returns 201** with `Location: /api/courses/{id}/enrollments/me`.
8. **A removal by staff is a column on the enrollment.** `RemovedBy` holds the remover's ID, and
   `IsBlocked` is derived from it. Lifting the block clears it, so who removed the student isn't kept
   after that. There is no foreign key, because it is audit data.
9. **Emails are hidden in the handler.** The roster repository always reads the email, and
   `GetCourseRosterQueryHandler` clears it for non-admins.
10. **"A student's enrollments" answers 404, not 403.** Its policy is `AuthenticatedUser`, so a student
    or an unlinked teacher can't tell whether the student exists.

## Complexity Assessment

- **Low.** 3 use cases with simple rules. The one tricky part is the race between concurrent
  enrollments, which is handled by the database index plus exception translation.
- **Coupling.** The enroll handler reads courses through `ICourseRepository`. The DbContext knows the
  index name `IX_Enrollments_CourseId_StudentId` as a string; renaming the index without updating it
  would silently break duplicate detection.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| The constraint name is a string in `SaveChangesAsync` | Npgsql only exposes the constraint name | A typed mapping table could replace it once more unique constraints need mapping |
