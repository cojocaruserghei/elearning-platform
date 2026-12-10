# Implementation Plan: Admin Assigns the Teacher of an Existing Course

**Branch**: `027-admin-assign-teacher` | **Date**: 2026-12-09 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/027-admin-assign-teacher/spec.md`

## Summary

The backend can already move a course to another teacher (001 FR-006b); nothing in the app uses it. This feature
adds the Admin's "Change teacher" dialog on the Details tab and extends the existing reassign use case. The change
is now refused while a session is Live or when the teacher is the same, writes a teacher-change history entry, and
notifies the new and the former teacher (in the app, live, and by email per their preference). All of this happens
in the same save (research R1–R6). Two read-only Admin queries are added: schedule clashes for the warning before
confirming (R8) and the history list (R9). Course reads and lists gain the teacher's name on details and an
Admin-only "inactive teacher" flag and filter (R7). Frontend: the dialog, the history, the badge and filter, two
notification types, and translations (R10).

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`, SDK per `global.json`); TypeScript 6 for the frontend

**Primary Dependencies**: existing only: FastEndpoints 9, MediatR 15, FluentValidation 12, EF Core 11 + Npgsql,
ASP.NET Identity, the 011 notification publisher, the 009 email outbox with Liquid templates, the 022
notifications hub; frontend: React 19, TanStack Query 5, React Router 7, i18next

**Storage**: PostgreSQL 17: new table `CourseTeacherChanges`; existing `Notifications` table (type as integer,
payload as JSON)

**Testing**: xUnit + Moq (`tests/EducationPlatform.UnitTests`), architecture tests; Vitest for the frontend

**Target Platform**: Web API (Kestrel, orchestrated by Aspire AppHost) + browser SPA

**Project Type**: Web application (Clean Architecture backend + React SPA)

**Layers touched**: Domain (new entity, two enum values, one guard), Application (extended command and two
queries, two new queries, notifier, emails), Infrastructure (configuration, repository, migration, queries,
templates), Api (one extended and two new endpoints, DTOs), Web (courses and notifications features, i18n)

**Schema change**: Yes: migration `AddCourseTeacherChanges`

**Performance Goals**: the teacher sees the notification within 5 seconds with the app open (SC-004); the
change adds one session read, one insert and two notifications to the existing save; the clash query is one
indexed join over two courses' sessions.

**Constraints**: the former teacher loses owner access in the same save (SC-002); exactly one notification per
teacher per change and none on failure (SC-003); `teacherIsActive` and the inactive filter are Admin-only.

**Scale/Scope**: 3 endpoints touched or added on Courses, 2 course reads extended, 2 notification types, 1 table,
about 4 new frontend components.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- [x] **I. Layers**: the entity and enum values in Domain; use cases, notifier, payload and email models in
  Application; EF configuration, repository, queries, migration and templates in Infrastructure; endpoints in Api.
  No new project reference.
- [x] **II. Domain**: `CourseTeacherChange` is sealed with a private constructor, `private set`, a `Create`
  factory that throws `ArgumentException`, and time passed in. `Course.ReassignTeacher` keeps its signature and gains
  a same-teacher guard.
- [x] **III. Use cases**: the reassign handler returns `Result.Failure` for the two new errors (`SessionLive`,
  `SameTeacher`); new queries `GetCourseTeacherClashes` and `GetCourseTeacherChanges` each have Query, Handler,
  Validator (clashes), Result and Error; `TimeProvider` and `ICurrentUser` are injected; one
  `SaveChangesAsync`.
- [x] **IV. Endpoints**: `GetCourseTeacherClashesEndpoint` and `GetCourseTeacherChangesEndpoint` are one class
  each, with DTOs in `Endpoints/Courses/DTO/`, policy `AdminOnly`, and every `Error` value mapped; the
  reassign endpoint maps its two new values.
- [x] **V. Persistence**: `CourseTeacherChangeConfiguration`, `CourseTeacherChangeRepository` behind
  `ICourseTeacherChangeRepository`, and migration `AddCourseTeacherChanges`. Cascade delete from `Courses` is a
  deliberate difference from the other children (research R4).
- [x] **VI. Tests**: unit tests for the entity, the extended handler and endpoint, the notifier, both new queries
  and endpoints, and the extended course queries (success and each error, research R11); Vitest for the frontend.
- [x] **VII. Frontend**: code stays in `src/features/courses/` and `src/features/notifications/`; HTTP through
  `api-client.ts` and TanStack Query hooks; the change, history, badge and filter are shown to Admins only; text in
  en, ro and ru.
- [x] **VIII. Realtime and email**: live delivery through the existing `NotificationPushInterceptor` after the
  save commits; email through `INotificationPublisher` and `IEmailOutbox`, never SMTP directly. No
  `ClassroomHub` or LiveKit change, because changes are refused while a session is Live.
- [x] **Quality gates**: `dotnet format --verify-no-changes`, `dotnet build`, unit and architecture tests,
  `npm run lint`, `npm run build`, `npm test`.

**Result**: passes with no exception. Re-checked after Phase 1 design: unchanged.

## Project Structure

### Documentation (this feature)

```text
specs/027-admin-assign-teacher/
├── spec.md
├── plan.md              # this file
├── research.md          # R1–R11
├── data-model.md        # CourseTeacherChange, reassign checks, notification types, read models
├── quickstart.md        # validation scenarios
├── contracts/
│   ├── course-teacher-api.md
│   └── notifications.md
├── checklists/
│   └── requirements.md
└── tasks.md             # /speckit-tasks output (not created yet)
```

### Source Code (repository root)

```text
src/
├── EducationPlatform.Domain/
│   ├── Entities/CourseTeacherChange.cs                                        # NEW
│   ├── Entities/Course.cs                                                     # MODIFIED: same-teacher guard
│   └── Enums/NotificationType.cs                                              # MODIFIED: CourseAssigned, CourseUnassigned
├── EducationPlatform.Application/
│   ├── Common/Interfaces/IUserProfileRepository.cs                            # MODIFIED: GetTeacherSummaryAsync
│   ├── Courses/
│   │   ├── Interfaces/ICourseTeacherChangeRepository.cs                       # NEW
│   │   ├── Models/CourseDetails.cs, TeacherClash.cs, CourseTeacherChangeItem.cs   # NEW
│   │   ├── Models/CourseListItem.cs, CourseListFilter.cs                      # MODIFIED: TeacherIsActive, InactiveTeacherOnly
│   │   └── UseCases/
│   │       ├── Commands/ReassignCourseTeacher/                                # MODIFIED: handler, Error (SessionLive, SameTeacher)
│   │       └── Queries/
│   │           ├── GetCourseById/                                             # MODIFIED: returns CourseDetails
│   │           ├── GetCourses/                                                # MODIFIED: inactive filter, Admin-only flag
│   │           ├── GetCourseTeacherClashes/                                   # NEW: Query, Handler, Validator, Result, Error
│   │           └── GetCourseTeacherChanges/                                   # NEW: Query, Handler, Result, Error
│   ├── CourseSessions/Interfaces/ICourseSessionRepository.cs                  # MODIFIED: GetTeacherClashesAsync
│   └── Notifications/
│       ├── Interfaces/ICourseTeacherNotifier.cs                               # NEW
│       ├── Services/CourseTeacherNotifier.cs                                  # NEW
│       ├── Payloads/CourseTeacherChangedPayload.cs                            # NEW
│       └── Emails/CourseAssignedEmail.cs, CourseUnassignedEmail.cs            # NEW
├── EducationPlatform.Infrastructure/
│   ├── Persistence/
│   │   ├── Configurations/CourseTeacherChangeConfiguration.cs                 # NEW
│   │   ├── Repositories/CourseTeacherChangeRepository.cs                      # NEW
│   │   ├── Repositories/CourseRepository.cs                                   # MODIFIED: IsActive in join, inactive filter
│   │   ├── Repositories/CourseSessionRepository.cs                            # MODIFIED: clash query
│   │   ├── Repositories/UserProfileRepository.cs                              # MODIFIED: teacher summary
│   │   ├── EducationPlatformDbContext.cs                                      # MODIFIED: DbSet
│   │   └── Migrations/<timestamp>_AddCourseTeacherChanges.cs                  # NEW
│   ├── Email/Templates/CourseAssigned/, CourseUnassigned/                     # NEW: {en,ro,ru}.{subject,txt,html}.liquid
│   └── DependencyInjection.cs                                                 # MODIFIED: repository, notifier
└── EducationPlatform.Api/Endpoints/Courses/
    ├── ReassignCourseTeacherEndpoint.cs                                       # MODIFIED: two new errors, response via CourseDetails
    ├── GetCourseByIdEndpoint.cs                                               # MODIFIED: new fields
    ├── GetCoursesEndpoint.cs                                                  # MODIFIED: inactiveTeacher, teacherIsActive
    ├── GetCourseTeacherClashesEndpoint.cs                                     # NEW
    ├── GetCourseTeacherChangesEndpoint.cs                                     # NEW
    └── DTO/                                                                   # NEW: clashes and changes request/response; MODIFIED: GetCourseByIdResponse, CourseListItemResponse, GetCoursesRequest

tests/EducationPlatform.UnitTests/
├── Domain/Entities/CourseTeacherChangeTests.cs                                # NEW
├── Domain/Entities/CourseTests.cs                                             # MODIFIED
├── Application/Courses/ReassignCourseTeacherCommandHandlerTests.cs            # MODIFIED
├── Application/Courses/GetCourseTeacherClashesQueryHandlerTests.cs            # NEW
├── Application/Courses/GetCourseTeacherChangesQueryHandlerTests.cs            # NEW
├── Application/Courses/GetCourseByIdQueryHandlerTests.cs, GetCoursesQueryHandlerTests.cs   # MODIFIED
├── Application/Notifications/CourseTeacherNotifierTests.cs                    # NEW
└── Api/Endpoints/Courses/                                                     # MODIFIED reassign; NEW clashes and changes endpoint tests

frontend/education-platform-web/src/
├── features/courses/
│   ├── api/courses-api.ts                                                     # MODIFIED: three calls
│   ├── hooks/use-reassign-course-teacher.ts, use-course-teacher-clashes.ts, use-course-teacher-changes.ts   # NEW
│   ├── components/CourseTeacherSection.tsx, ChangeTeacherDialog.tsx, TeacherChangeHistory.tsx             # NEW
│   ├── components/CourseDetailsTab.tsx, CourseCard.tsx, CourseFilters.tsx, TeacherPicker.tsx               # MODIFIED
│   ├── course-filters.ts                                                      # MODIFIED: inactiveTeacher in the URL
│   └── types.ts                                                               # MODIFIED
├── features/notifications/types.ts, notification-text.ts, notification-target.ts, notification-icons.ts   # MODIFIED
└── i18n/locales/{en,ro,ru}/translation.json                                   # MODIFIED
```

**Structure Decision**: every change fits the existing four layers and the `courses` and `notifications` frontend
features. The history and both queries belong to the Courses feature because they are about a course; the
notifier sits with the other notifiers in `Application/Notifications`. `TeacherPicker` gains an `excludeId` prop so
the dialog can hide the current teacher without a copy of the component.

## Agent Hand-off

- **Backend** owns the contract changes in [contracts/course-teacher-api.md](contracts/course-teacher-api.md) and
  [contracts/notifications.md](contracts/notifications.md), the migration and all `src/` and `tests/` work.
- **Frontend** updates `types.ts` and the API modules after the backend DTOs are in place.
- **Platform**: no change (no new service, port or configuration).

## Complexity Tracking

No constitution violation to justify.
