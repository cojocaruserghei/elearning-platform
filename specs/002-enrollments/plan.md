# Implementation Plan: Enrollments

**Branch**: `feature/course_enroll` (historical) | **Date**: 2026-12-04 | **Spec**: [spec.md](./spec.md)

**Input**: Reverse-engineered from the existing implementation. **Status: migrated.**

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

**Testing**: xUnit + Moq; 7 test files, 43 tests (domain, 3 handlers, 3 endpoints)

**Target Platform**: Web API

**Project Type**: Web application (backend only for this feature)

**Layers touched**: Domain, Application, Infrastructure, Api

**Schema change**: Yes, 2 migrations

**Size**: 25 source files (~770 lines), 7 test files (~1,530 lines)

**Depends on**: `ICourseRepository` from [001-course-management](../001-course-management/plan.md)

## Constitution Check

Checked against `.specify/memory/constitution.md` v1.0.1:

- [x] **I. Layers**: `IEnrollmentRepository` and `DuplicateEnrollmentException` live in Application. Infrastructure implements the repository and translates the Postgres error.
- [x] **II. Domain**: sealed `Enrollment`, private setters, `Create`/`Withdraw`/`Reactivate`, time passed in.
- [ ] **III. Use cases**: both commands follow the pattern, with enum errors. **`GetMyEnrollmentsQueryHandler` throws `UnauthorizedAccessException`** instead (Gap 1).
- [x] **IV. Endpoints**: each `Error` value maps to 403, 404 or 409 with ProblemDetails. *Minor*: Enroll writes its 201 response by hand (Gap 3).
- [x] **V. Persistence**: `EnrollmentConfiguration` with a unique composite index; repository projects to `EnrollmentWithCourse`.
- [x] **VI. Tests**: every handler and endpoint has tests. One 409 case is not tested at endpoint level (Gap 8).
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
├── DTO/EnrollmentWithCourse.cs                  # read model for the list
├── Exceptions/DuplicateEnrollmentException.cs
├── Interfaces/IEnrollmentRepository.cs          # GetByCourseAndStudentAsync, GetByStudentAsync, AddAsync
└── UseCases/
    ├── Commands/EnrollStudent/                  # Command, Handler, Validator, Result, Error
    ├── Commands/WithdrawEnrollment/             # Command, Handler, Validator, Result, Error
    └── Queries/GetMyEnrollments/                # Query, Handler (throws), Validator, Result

src/EducationPlatform.Infrastructure/Persistence/
├── EducationPlatformDbContext.cs                # SaveChangesAsync: unique violation → DuplicateEnrollmentException
├── Configurations/EnrollmentConfiguration.cs
├── Repositories/EnrollmentRepository.cs
└── Migrations/20261201120402_AddEnrollments.cs, 20261201210458_FixEnrollmentCourseRelationship.cs

src/EducationPlatform.Api/Endpoints/Enrollments/
├── EnrollStudentEndpoint.cs                     # POST /api/courses/{id}/enrollments
├── WithdrawEnrollmentEndpoint.cs                # DELETE /api/courses/{id}/enrollments
├── GetMyEnrollmentsEndpoint.cs                  # GET /api/me/enrollments
└── DTO/

tests/EducationPlatform.UnitTests/
├── Domain/Entities/EnrollmentTests.cs           # 8
├── Application/Enrollments/                     # Enroll 11, Withdraw 7, GetMy 5
└── Api/Endpoints/Enrollments/                   # 4 + 4 + 4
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
5. **Course status is checked only when enrolling.** Withdrawing and listing ignore it.
6. **The list is a database projection.** `GetByStudentAsync` selects `EnrollmentWithCourse`
   directly, avoiding a separate course lookup per row.
7. **Withdraw returns 204, enroll returns 201.**

## Complexity Assessment

- **Low.** 3 use cases with simple rules. The one tricky part is the race between concurrent
  enrollments, which is handled by the database index plus exception translation.
- **Coupling.** The enroll handler reads courses through `ICourseRepository`. The DbContext knows the
  index name `IX_Enrollments_CourseId_StudentId` as a string; renaming the index without updating it
  would silently break duplicate detection.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| `GetMyEnrollmentsQueryHandler` throws for non-students (Principle III) | Not justified. Queries have no Error enum pattern yet. | — tracked as Gap 1 / task T026 |
| The constraint name is a string in `SaveChangesAsync` | Npgsql only exposes the constraint name | A typed mapping table could replace it once more unique constraints need mapping |
