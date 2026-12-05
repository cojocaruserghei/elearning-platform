---

description: "Task list for 008 Course Invitations"
---

# Tasks: Course Invitations

**Input**: Design documents from `specs/008-course-invitations/`

**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md),
[data-model.md](./data-model.md), [contracts/course-invitations-api.md](./contracts/course-invitations-api.md),
[quickstart.md](./quickstart.md)

**Tests**: Included, for three reasons:
- Constitution Principle VI asks for unit tests on new behavior.
- SC-003 says "(tested)": no use after the first session start, an unpublish or an archive.
- The filtered unique indexes (FR-005), the exact-email search (FR-014) and the one-save rules (FR-009,
  FR-012) can only be shown by integration tests.

**Delivery now that 009 and 011 exist**: research R1 planned a "deliver" step that did nothing until
009 (email) and 011 (notifications) shipped. Both are implemented, so the send handler fills that step
now:
- one `CourseInvitation` email per `invited` row through `IEmailOutbox.Enqueue`, ignoring the email
  opt-out (FR-010; 009 contracts/email-outbox.md "Adding an email type")
- one `InvitationReceived` notification per invited registered student, with `Email = null` (FR-011;
  011 contracts/notification-publisher.md "Plugging in a later feature")

Both are added before the handler's single save. The email body is built while the plain token is
still in memory (R1), and the token is never logged or put in a job payload. The copyable link in the
send response stays (R1). The frontend already renders `InvitationReceived` notifications and links
them to `/invitations` (011).

**Organization**: Tasks are grouped by user story in the spec's priority order: US1 (P1), US2 (P1),
US3 (P1), US4 (P2). Story labels keep the spec's numbers.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on unfinished tasks)
- **[Story]**: The user story the task belongs to (US1–US4)
- Short forms below: `domain/` is `src/EducationPlatform.Domain/`, `app/` is
  `src/EducationPlatform.Application/`, `infra/` is `src/EducationPlatform.Infrastructure/`, `api/` is
  `src/EducationPlatform.Api/`, `web/` is `frontend/education-platform-web/src/`, `unit/` is
  `tests/EducationPlatform.UnitTests/`, `integ/` is `tests/EducationPlatform.IntegrationTests/`. Every
  task still names the full path.

## Commands

```powershell
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj
dotnet format EducationPlatform.slnx --verify-no-changes
```

From `frontend/education-platform-web`:

```powershell
npm run lint
npm run build
npm run test
```

## Agent hand-off (AGENTS.md)

- **Backend** owns Phases 1–2 backend tasks and every `src/` and `tests/` task, including the
  migration. It delivers the contract in
  [contracts/course-invitations-api.md](./contracts/course-invitations-api.md), with the changed
  enroll body, before the Frontend starts on a story's UI.
- **Frontend** owns every `web/` task. It builds against the contract and changes no `src/` file.
- **Platform** owns the `docs/` task in the Polish phase. No compose, AppHost or `.env.example` change
  is needed.

---

## Phase 1: Setup (shared types and constants)

**Purpose**: The enum, the limits and the frontend types that every later task uses.

- [X] T001 [P] Create `InvitationStatus` in src/EducationPlatform.Domain/Enums/InvitationStatus.cs with the values and numbers from data-model.md `InvitationStatus` (the type of data-model.md `CourseInvitation.Status`)
- [X] T002 [P] Create the static `InvitationRules` class in src/EducationPlatform.Application/CourseInvitations/InvitationRules.cs with data-model.md `InvitationRules.MaxRecipientsPerRequest`, `InvitationRules.MaxNewInvitationsPerCoursePerDay`, `InvitationRules.MaxEmailLength`, `InvitationRules.MinStudentSearchLength`, `InvitationRules.MaxStudentSearchPageSize` and `InvitationRules.MaxMyInvitations`
- [X] T003 [P] Create frontend/education-platform-web/src/features/invitations/types.ts mirroring the contract: `StudentOption`, `InvitationOutcome`, `InvitationRecipientResult`, `SendInvitationsRequest`/`Response`, `InvitationStatus`, `CourseInvitationListItem`, `MyInvitation`, `InvitationPreview`, and `InviteFormValues` (data-model.md `InviteFormValues.students`, `InviteFormValues.emailsText`)

---

## Phase 2: Foundational (blocking prerequisites)

**Purpose**: The entity, tokens, validity rule, persistence and shared lookups. Every story needs them.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete.

### Domain and Application core

- [X] T004 [P] Write unit tests for the entity in tests/EducationPlatform.UnitTests/Domain/Entities/CourseInvitationTests.cs: both factories set `Pending`, `CreatedAt` and a null `RespondedAt`; each factory throws `ArgumentException` for an empty ID, a token hash that isn't 64 lowercase hex characters, and a blank, too long or not normalized email; `Accept`, `Decline`, `Revoke` and `Expire` set the status and `RespondedAt`, and throw `InvalidOperationException` when not Pending; `IsFor` matches by student ID or by email
- [X] T005 Create the sealed `CourseInvitation` entity in src/EducationPlatform.Domain/Entities/CourseInvitation.cs with `private set` properties for data-model.md `CourseInvitation.Id`, `CourseInvitation.CourseId`, `CourseInvitation.InvitedByTeacherId`, `CourseInvitation.StudentId`, `CourseInvitation.Email`, `CourseInvitation.TokenHash`, `CourseInvitation.Status`, `CourseInvitation.CreatedAt` and `CourseInvitation.RespondedAt`; the factories `CreateForStudent` and `CreateForEmail`; the methods `Accept`, `Decline`, `Revoke`, `Expire` (BR-001, BR-002); and `IsFor(userId, normalizedEmail)` (makes T004 pass)
- [X] T006 [P] Write unit tests in tests/EducationPlatform.UnitTests/Application/CourseInvitations/InvitationTokensTests.cs and tests/EducationPlatform.UnitTests/Application/CourseInvitations/InvitationEmailsTests.cs: tokens are 43 base64url characters, unique across calls, and `Hash` is stable 64 lowercase hex; `IsWellFormed` rejects other lengths and characters; email normalization trims and lowercases with the invariant culture, and validity rejects addresses over the limit and malformed ones
- [X] T007 Create the static `InvitationTokens` class (`Create()` returning `(token, hash)`, `Hash(token)`, `IsWellFormed(token)`; research R2) in src/EducationPlatform.Application/CourseInvitations/InvitationTokens.cs, producing data-model.md `CourseInvitation.TokenHash` with `System.Security.Cryptography` only
- [X] T008 Create the static `InvitationEmails` class (`Normalize`, `IsValid` using FluentValidation's email rule and data-model.md `InvitationRules.MaxEmailLength`) in src/EducationPlatform.Application/CourseInvitations/InvitationEmails.cs, producing the normalized form of data-model.md `CourseInvitation.Email` (research R6 step 2)
- [X] T009 Create `ICourseInvitationRepository` in src/EducationPlatform.Application/CourseInvitations/Interfaces/ICourseInvitationRepository.cs with: `Add`, `GetByTokenHashAsync`, `GetByIdAsync` (tracked), `GetPendingByCourseForUpdateAsync`, `CountCreatedSinceAsync(courseId, since)`, `GetForTargetsAsync(courseId, studentIds, emails)` (any status), `FindPendingForUserAsync(courseId, userId, normalizedEmail)`, `ListByCourseAsync(courseId, storedStatuses, page, pageSize)` (`storedStatuses` an optional set) and `ListPendingForUserAsync(userId, normalizedEmail, max)`
- [X] T010 [P] Add `HasStartedSessionAsync(courseId)` (any Live or Completed session; research R4) to src/EducationPlatform.Application/CourseSessions/Interfaces/ICourseSessionRepository.cs and implement it in src/EducationPlatform.Infrastructure/Persistence/Repositories/CourseSessionRepository.cs
- [X] T011 [P] Add `GetDisplayNamesAsync(IReadOnlyCollection<Guid>)` returning a dictionary (research R15) to src/EducationPlatform.Application/Common/Interfaces/IUserProfileRepository.cs and implement it in one query in src/EducationPlatform.Infrastructure/Persistence/Repositories/UserProfileRepository.cs
- [X] T012 [P] Add the `AccountMatch` record (`Id`, `NormalizedEmail`, `IsActive`, `IsStudent`) in src/EducationPlatform.Application/Identity/DTO/AccountMatch.cs, and `FindByEmailsAsync(normalizedEmails)` and `FindByIdsAsync(ids)` to src/EducationPlatform.Application/Identity/Interfaces/IIdentityService.cs, each one query, implemented in src/EducationPlatform.Infrastructure/Identity/IdentityService.cs (research R6 steps 3–4)
- [X] T013 [P] Write unit tests in tests/EducationPlatform.UnitTests/Application/CourseInvitations/InvitationValidityTests.cs for every row of data-model.md "Validity": usable only when Pending, Published and nothing started; shown as Expired or Revoked otherwise; other statuses shown as stored; `StoredStatusesFor(shownStatus, course, hasStartedSession)` returns the stored statuses to query for each shown-status filter (for example Expired → {Expired, Pending} after a start, Pending → none after a start or when not Published)
- [X] T014 Create `InvitationValidity` (`IsUsable(invitation, course, hasStartedSession)`, `ShownStatus(...)` and `StoredStatusesFor(...)`) in src/EducationPlatform.Application/CourseInvitations/InvitationValidity.cs, reading data-model.md `CourseInvitation.Status` (research R4; makes T013 pass)

### Persistence

- [X] T015 Create `CourseInvitationConfiguration` in src/EducationPlatform.Infrastructure/Persistence/Configurations/CourseInvitationConfiguration.cs: data-model.md `CourseInvitation.CourseId`, `CourseInvitation.InvitedByTeacherId` and `CourseInvitation.StudentId` as Restrict foreign keys; data-model.md `CourseInvitation.Email` as `varchar(256)`; data-model.md `CourseInvitation.TokenHash` as `char(64)`; data-model.md `CourseInvitation.Status` as `int`; data-model.md `CourseInvitation.CreatedAt` and `CourseInvitation.RespondedAt` as `timestamp with time zone`; every index in data-model.md "Table and indexes", including both filtered unique indexes, and the check constraint `CK_CourseInvitations_Target`
- [X] T016 Add `DbSet<CourseInvitation>` to src/EducationPlatform.Infrastructure/Persistence/EducationPlatformDbContext.cs, create src/EducationPlatform.Infrastructure/Persistence/Repositories/CourseInvitationRepository.cs implementing T009, and register it in src/EducationPlatform.Infrastructure/DependencyInjection.cs
- [X] T017 Generate the `AddCourseInvitations` migration in src/EducationPlatform.Infrastructure/Persistence/Migrations/ with `dotnet ef migrations add AddCourseInvitations --project src/EducationPlatform.Infrastructure --startup-project src/EducationPlatform.Api`, and check that it creates the table, the check constraint and all six indexes with their filters
- [X] T018 [P] Write integration tests in tests/EducationPlatform.IntegrationTests/CourseInvitations/CourseInvitationRepositoryTests.cs: a second Pending invitation for the same course and student, or course and email, violates the index, but a second one after a Decline or Revoke doesn't; the check constraint refuses both or neither target; `GetByTokenHashAsync`; `CountCreatedSinceAsync` counts only the given course since the given time; `HasStartedSessionAsync` ignores Scheduled and Cancelled sessions; `GetDisplayNamesAsync`; `FindByEmailsAsync` and `FindByIdsAsync` report role and active state

### Shared API and frontend plumbing

- [X] T019 [P] Create src/EducationPlatform.Api/Endpoints/CourseInvitations/InvitationConflicts.cs with the fixed `detail` texts from the contract "Error texts" and helpers that send a 409 or 429 ProblemDetails (with the `remainingToday` extension for 429)
- [X] T020 [P] Create frontend/education-platform-web/src/features/invitations/api/invitations-api.ts with one function per contract endpoint through `src/lib/api-client.ts`, and an `invitationKeys` query-key factory
- [X] T021 [P] Add the `invitations` group to frontend/education-platform-web/src/lib/problem-messages.ts mapping each contract `detail` to its `invitations.errors.*` key, with `invitations.errors.notOwner` for an owner-endpoint 403, and add those keys in en, ro and ru in frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: The table exists, invitations can be built and stored, and validity is computed in one place.

---

## Phase 3: User Story 1 - Invite registered students (Priority: P1) 🎯 MVP (with US2 and US3)

**Goal**: The owning teacher searches Active Students, selects several, and invites them. Each invited
student gets a Pending invitation, an in-app notification and an email, and the response reports an
outcome per student.

**Independent Test**: As the owner of a Published course, invite two students, one of them already
enrolled. The response says one `invited` and one `alreadyEnrolled`; the invited student has an
`InvitationReceived` notification and a `CourseInvitation` email in Mailpit (quickstart §3–§4).

### Tests for User Story 1

- [X] T022 [P] [US1] Write unit tests in tests/EducationPlatform.UnitTests/Application/Identity/SearchStudentsQueryHandlerTests.cs and tests/EducationPlatform.UnitTests/Application/Identity/SearchStudentsQueryValidatorTests.cs: search shorter than 3 or longer than 256 after trimming, page below 1 and page size outside 1–50 fail; the handler passes the trimmed text and paging to `SearchStudentsAsync` and returns no email
- [X] T023 [P] [US1] Write unit tests in tests/EducationPlatform.UnitTests/Application/CourseInvitations/SendCourseInvitationsCommandValidatorTests.cs and tests/EducationPlatform.UnitTests/Application/CourseInvitations/SendCourseInvitationsCommandHandlerTests.cs for the student path: non-Teacher, Admin and other teacher → `Forbidden`; unknown course → `NotFound`; Draft or Archived → `CourseNotPublished`; started session → `CourseStarted`; duplicate IDs invited once; non-Student or deactivated IDs → `notAStudent`; `alreadyEnrolled`, `alreadyInvited` and `declined` classification; daily limit refuses the whole request with `remainingToday` and saves nothing; a unique-constraint violation on save → `ConcurrentChange`; one `InvitationReceived` notification (with `Email = null`) and one `CourseInvitation` email per `invited` student, even with email notifications turned off, and nothing for skipped rows; one save; rows in input order with a `link` only on `invited` rows
- [X] T024 [P] [US1] Write integration tests in tests/EducationPlatform.IntegrationTests/Identity/SearchStudentsTests.cs: display name substring ignoring case; full email matches, partial email doesn't; Teachers, Admins and deactivated Students never appear; order by display name then ID

### Implementation for User Story 1

- [X] T025 [P] [US1] Create the `StudentOption` record in src/EducationPlatform.Application/Identity/DTO/StudentOption.cs with data-model.md `StudentOption.id`, `StudentOption.displayName` and `StudentOption.avatarUrl` (always null until 014), and add `SearchStudentsAsync(search, page, pageSize)` to src/EducationPlatform.Application/Identity/Interfaces/IIdentityService.cs, implemented in src/EducationPlatform.Infrastructure/Identity/IdentityService.cs as research R9 describes (Student role, active, display name contains or `NormalizedEmail` equals)
- [X] T026 [US1] Create the `SearchStudents` use case (query, validator using data-model.md `InvitationRules.MinStudentSearchLength` and `InvitationRules.MaxStudentSearchPageSize` for the data-model.md "StudentOption" query rules, handler, result, error) in src/EducationPlatform.Application/Identity/UseCases/Queries/SearchStudents/ (makes T022 pass)
- [X] T027 [US1] Create `SearchStudentsEndpoint` (`GET /api/students`, policy `TeacherOrAdmin`) with request and response DTOs in src/EducationPlatform.Api/Endpoints/Students/SearchStudentsEndpoint.cs and src/EducationPlatform.Api/Endpoints/Students/DTO/, plus endpoint tests in tests/EducationPlatform.UnitTests/Api/Endpoints/Students/SearchStudentsEndpointTests.cs
- [X] T028 [P] [US1] Create the `CourseInvitationEmail` record (`IEmailMessage`, `TemplateName => "CourseInvitation"`, with course title, teacher name and the invitation path) in src/EducationPlatform.Application/CourseInvitations/Emails/CourseInvitationEmail.cs
- [X] T029 [P] [US1] Add the nine CRLF templates in src/EducationPlatform.Infrastructure/Email/Templates/CourseInvitation/ (`en`, `ro`, `ru` × `.subject.liquid`, `.html.liquid`, `.txt.liquid`) with the link built from `{{ appUrl }}` and the path, and add a sample model to tests/EducationPlatform.UnitTests/Infrastructure/Email/EmailTemplateSetTests.cs
- [X] T030 [US1] Create the `SendCourseInvitations` use case in src/EducationPlatform.Application/CourseInvitations/UseCases/Commands/SendCourseInvitations/: the command with data-model.md `SendCourseInvitationsCommand.CourseId`, `SendCourseInvitationsCommand.StudentIds` and `SendCourseInvitationsCommand.Emails`; the validator for those fields and the 1–50 total from data-model.md `InvitationRules.MaxRecipientsPerRequest`; the result with data-model.md `InvitationRecipientResult.studentId`, `InvitationRecipientResult.email`, `InvitationRecipientResult.outcome`, `InvitationRecipientResult.invitationId` and `InvitationRecipientResult.link`, plus `invited`, `skipped` and `remainingToday`; the error enum; and the handler for the student path (research R6 steps 1, 4, 6, 7, 8 and R8) using data-model.md `InvitationRules.MaxNewInvitationsPerCoursePerDay` from 00:00 UTC (`TimeProvider`) and setting data-model.md `CourseInvitation.InvitedByTeacherId` to the course's teacher (R14). Its deliver step publishes `InvitationReceived` through `INotificationPublisher` with `InvitationReceivedPayload` and `Email = null`, and enqueues one `CourseInvitationEmail` per invited row through `IEmailOutbox`, in the recipient's `PreferredLanguage` from `IRecipientDirectory` or English, all before the single save (makes T023 pass)
- [X] T031 [US1] Create `SendCourseInvitationsEndpoint` (`POST /api/courses/{id}/invitations`, policy `AuthenticatedUser`) with DTOs in src/EducationPlatform.Api/Endpoints/CourseInvitations/SendCourseInvitationsEndpoint.cs and src/EducationPlatform.Api/Endpoints/CourseInvitations/DTO/, mapping `Forbidden` → 403, `NotFound` → 404, `CourseNotPublished`, `CourseStarted` and `ConcurrentChange` → 409, `DailyLimitReached` → 429 with `remainingToday`; plus tests in tests/EducationPlatform.UnitTests/Api/Endpoints/CourseInvitations/SendCourseInvitationsEndpointTests.cs
- [X] T032 [US1] Write integration tests in tests/EducationPlatform.IntegrationTests/CourseInvitations/InvitationLifecycleTests.cs: a send stores the invitations, the notifications and the outbox emails in one save; two concurrent sends for the same student end with one `invited` and one `ConcurrentChange`, and a retry reports `alreadyInvited`; the outbox row's `ModelJson` contains the invitation link, and after 009 marks it Sent, `ModelJson` is null and no table other than `CourseInvitations` (hash only) holds the token (FR-007)

### Frontend for User Story 1

- [X] T033 [P] [US1] Create frontend/education-platform-web/src/features/invitations/hooks/use-student-search.ts (TanStack Query, enabled from 3 characters, 300 ms debounce) and frontend/education-platform-web/src/features/invitations/hooks/use-invitation-mutations.ts with `useSendInvitations` (invalidates the course's invitation list)
- [X] T034 [P] [US1] Create frontend/education-platform-web/src/features/invitations/components/StudentPicker.tsx: multi-select search with display name and avatar initials, never an email
- [X] T035 [P] [US1] Create frontend/education-platform-web/src/features/invitations/components/InviteResults.tsx: a results table with the translated outcome per row and "Copy link" (frontend origin plus `link`) on `invited` rows
- [X] T036 [US1] Create frontend/education-platform-web/src/features/invitations/components/InviteDialog.tsx using StudentPicker and InviteResults, with the count against 50 and errors through `problem-messages.ts`
- [X] T037 [US1] Create frontend/education-platform-web/src/features/invitations/components/InvitationsTab.tsx with the Invite button and the closed states ("…course has started", "…isn't published"), and add the tab (`?tab=invitations`) to frontend/education-platform-web/src/features/courses/components/CourseManagementView.tsx, shown only to the course's teacher, never to Admins
- [X] T038 [US1] Add the US1 keys (tab, picker, dialog, outcomes, closed states) in en, ro and ru in frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: Teachers can invite registered students, who get a notification and an email.

---

## Phase 4: User Story 2 - Invite by email (Priority: P1)

**Goal**: The owner pastes addresses. Each valid one gets a Pending invitation and an email; the link
lands on the catalog page with a banner, and only an account with the invited email can enroll with it.

**Independent Test**: Invite an unregistered address, open the link from Mailpit, register with that
address, and enroll (quickstart §5).

### Tests for User Story 2

- [X] T039 [P] [US2] Write unit tests in frontend/education-platform-web/src/features/invitations/email-list.test.ts: splits on newlines, commas, semicolons and spaces; trims; drops empties; removes duplicates ignoring case
- [X] T040 [P] [US2] Add email-path cases to tests/EducationPlatform.UnitTests/Application/CourseInvitations/SendCourseInvitationsCommandHandlerTests.cs and SendCourseInvitationsCommandValidatorTests.cs: an address over 320 characters fails validation; duplicates ignoring case are invited once; malformed → `invalidEmail`; an Active Student's address becomes a student invitation with a notification; another account's address → `notAStudent`; an unknown address gets an email invitation and an English email; a student given both by ID and by email is one target and both rows report the same outcome; `declined` and `alreadyInvited` by email
- [X] T041 [P] [US2] Write unit tests in tests/EducationPlatform.UnitTests/Application/CourseInvitations/GetInvitationPreviewQueryHandlerTests.cs: malformed or unknown token → `NotFound` without a lookup for malformed ones; the result has no recipient data and `isUsable` follows `InvitationValidity`
- [X] T042 [P] [US2] Add invitation cases to tests/EducationPlatform.UnitTests/Application/Enrollments/EnrollStudentCommandHandlerTests.cs: with a token, unknown, malformed, another course's or not usable → `InvitationNotValid`; another student's or another email's → `InvitationForAnotherUser`; a matching token accepts the invitation, lifts a removal block and enrolls in one save; without a token, a Pending invitation for the user's ID or email is accepted the same way; with none, the 002 rules (including the block) apply unchanged

### Implementation for User Story 2

- [X] T043 [US2] Extend the `SendCourseInvitations` handler in src/EducationPlatform.Application/CourseInvitations/UseCases/Commands/SendCourseInvitations/SendCourseInvitationsCommandHandler.cs with the email path (research R6 steps 2, 3 and 5): validate data-model.md `SendCourseInvitationsCommand.Emails` entries, normalize them into data-model.md `CourseInvitation.Email` with `InvitationEmails`, resolve them with `FindByEmailsAsync`, and merge with the student targets (makes T040 pass)
- [X] T044 [US2] Create the `GetInvitationPreview` use case in src/EducationPlatform.Application/CourseInvitations/UseCases/Queries/GetInvitationPreview/ returning data-model.md `InvitationPreview.courseId`, `InvitationPreview.courseTitle`, `InvitationPreview.teacherDisplayName`, `InvitationPreview.isUsable` and `InvitationPreview.kind` (research R10; makes T041 pass)
- [X] T045 [US2] Create src/EducationPlatform.Api/Services/InvitationRateLimiting.cs (fixed window, 30 per minute per client IP, like `CatalogRateLimiting`), register it in src/EducationPlatform.Api/Program.cs, and create `GetInvitationPreviewEndpoint` (`GET /api/invitations/{token}`, `AllowAnonymous`) in src/EducationPlatform.Api/Endpoints/CourseInvitations/GetInvitationPreviewEndpoint.cs with tests in tests/EducationPlatform.UnitTests/Api/Endpoints/CourseInvitations/GetInvitationPreviewEndpointTests.cs
- [X] T046 [US2] Change the `EnrollStudent` use case in src/EducationPlatform.Application/Enrollments/UseCases/Commands/EnrollStudent/: add `InvitationToken` to the command, the `InvitationNotValid` and `InvitationForAnotherUser` errors, and the handler steps from research R3, reading the user's email once through `IIdentityService.FindByIdAsync` after the step-1 checks, and calling `Accept(now)` before the single save (002 FR-006d; makes T042 pass)
- [X] T047 [US2] Change src/EducationPlatform.Api/Endpoints/Enrollments/EnrollStudentEndpoint.cs and its DTO to accept the optional `{ invitationToken }` body (an empty body works as before) and map `InvitationForAnotherUser` → 403 and `InvitationNotValid` → 409 with the contract texts; add cases to tests/EducationPlatform.UnitTests/Api/Endpoints/Enrollments/EnrollStudentEndpointTests.cs
- [X] T048 [US2] Add to tests/EducationPlatform.IntegrationTests/CourseInvitations/InvitationLifecycleTests.cs: enrolling with an email invitation's token as an account with that email is Active and Accepted in one save; a removed student who is invited again enrolls and the block is gone; another account's enroll with the token gets 403

### Frontend for User Story 2

- [X] T049 [P] [US2] Create frontend/education-platform-web/src/features/invitations/email-list.ts with `parseEmailList` for data-model.md `InviteFormValues.emailsText` (makes T039 pass)
- [X] T050 [US2] Add the email box to frontend/education-platform-web/src/features/invitations/components/InviteDialog.tsx, counting parsed addresses plus selected students against 50
- [X] T051 [P] [US2] Create frontend/education-platform-web/src/features/invitations/hooks/use-invitation-preview.ts and frontend/education-platform-web/src/features/invitations/components/InvitationBanner.tsx ("You were invited by {teacher}" or "This invitation is no longer valid")
- [X] T052 [US2] Add an optional invitation token to `enroll` in frontend/education-platform-web/src/features/enrollments/api/enrollments-api.ts; in frontend/education-platform-web/src/pages/CatalogCoursePage.tsx read `?invitation=`, show the banner, and keep the full URL as `returnTo` for Log in and Register; in frontend/education-platform-web/src/features/catalog/components/CatalogEnrollButton.tsx send the token, show the 409 message with a plain enroll option, and show the 403 other-email message
- [X] T053 [US2] Add the US2 keys (email box, banner, enroll messages) in en, ro and ru in frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: People without an account can be invited by email and enroll from the link.

---

## Phase 5: User Story 3 - Accept or decline (Priority: P1)

**Goal**: A student sees their usable invitations, enrolls from one, or declines one for good.

**Independent Test**: As an invited student, open "My invitations", enroll from one and see it Accepted;
decline another and see it gone, and a new invite to that course reports `declined` (quickstart §6).

### Tests for User Story 3

- [X] T054 [P] [US3] Write unit tests in tests/EducationPlatform.UnitTests/Application/CourseInvitations/GetMyInvitationsQueryHandlerTests.cs: a non-Student gets an empty list; invitations match by ID or normalized email; unusable ones are left out; at most 50, newest first; teacher display names come from one lookup
- [X] T055 [P] [US3] Write unit tests in tests/EducationPlatform.UnitTests/Application/CourseInvitations/DeclineInvitationCommandHandlerTests.cs: non-Student → `Forbidden`; another person's or unknown invitation → `NotFound`; not Pending → `NotPending`; Pending but not usable → `NoLongerValid`; otherwise Declined in one save

### Implementation for User Story 3

- [X] T056 [US3] Create the `GetMyInvitations` use case in src/EducationPlatform.Application/CourseInvitations/UseCases/Queries/GetMyInvitations/ returning data-model.md `MyInvitation.invitationId`, `MyInvitation.courseId`, `MyInvitation.courseTitle`, `MyInvitation.teacherDisplayName` and `MyInvitation.sentAt`, limited by data-model.md `InvitationRules.MaxMyInvitations` (research R12; makes T054 pass)
- [X] T057 [US3] Create the `DeclineInvitation` use case in src/EducationPlatform.Application/CourseInvitations/UseCases/Commands/DeclineInvitation/, which sets data-model.md `CourseInvitation.Status` and `CourseInvitation.RespondedAt` through `Decline(now)` (research R11, R12; makes T055 pass)
- [X] T058 [US3] Create `GetMyInvitationsEndpoint` (`GET /api/me/invitations`) and `DeclineInvitationEndpoint` (`POST /api/me/invitations/{invitationId}/decline`, 204; 403, 404, 409 with the contract texts) in src/EducationPlatform.Api/Endpoints/CourseInvitations/, with tests in tests/EducationPlatform.UnitTests/Api/Endpoints/CourseInvitations/

### Frontend for User Story 3

- [X] T059 [P] [US3] Create frontend/education-platform-web/src/features/invitations/hooks/use-my-invitations.ts and add `useDeclineInvitation` to frontend/education-platform-web/src/features/invitations/hooks/use-invitation-mutations.ts (invalidates "my invitations")
- [X] T060 [US3] Create frontend/education-platform-web/src/pages/MyInvitationsPage.tsx (a card per invitation with course, teacher and date sent, "View course" to `/catalog/{courseId}`, "Decline" with a confirmation, an empty state) and add the `/invitations` route with `RoleProtectedRoute(['Student'])` in frontend/education-platform-web/src/App.tsx
- [X] T061 [US3] Add the "My invitations" item with the count to frontend/education-platform-web/src/components/layout/AppSidebar.tsx and a card shown when the count is above 0 to frontend/education-platform-web/src/pages/DashboardPage.tsx, both for Students only
- [X] T062 [US3] Add the US3 keys in en, ro and ru in frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: The whole invite-to-enroll loop works, with a final decline.

---

## Phase 6: User Story 4 - Track and revoke invitations (Priority: P2)

**Goal**: The owner lists the course's invitations by shown status and revokes Pending ones.
Unpublishing or archiving revokes Pending invitations, and the first session start expires them, each
in the same save (FR-012, SC-003).

**Independent Test**: In the Invitations tab, filter by status and revoke a Pending invitation; its link
then says "no longer valid". Unpublish with two Pending invitations → both Revoked; start the first
session → the rest Expired (quickstart §7).

### Tests for User Story 4

- [X] T063 [P] [US4] Write unit tests in tests/EducationPlatform.UnitTests/Application/CourseInvitations/GetCourseInvitationsQueryHandlerTests.cs and its validator tests: non-owner and Admin → `Forbidden`; unknown course → `NotFound`; page and page size 1–100; filtering by shown status; email rows show the email, student rows the display name; sender names from one lookup
- [X] T064 [P] [US4] Write unit tests in tests/EducationPlatform.UnitTests/Application/CourseInvitations/RevokeCourseInvitationCommandHandlerTests.cs: non-owner and Admin → `Forbidden`; unknown course, or an invitation in another course → `NotFound`; not Pending → `NotPending`; otherwise Revoked in one save
- [X] T065 [P] [US4] Add cases to tests/EducationPlatform.UnitTests/Application/Courses/UnpublishCourseCommandHandlerTests.cs, tests/EducationPlatform.UnitTests/Application/Courses/ArchiveCourseCommandHandlerTests.cs and tests/EducationPlatform.UnitTests/Application/CourseSessions/StartCourseSessionCommandHandlerTests.cs: Pending invitations are revoked or expired before the single save, and none present doesn't change the outcome

### Implementation for User Story 4

- [X] T066 [US4] Create the `GetCourseInvitations` use case in src/EducationPlatform.Application/CourseInvitations/UseCases/Queries/GetCourseInvitations/ returning data-model.md `CourseInvitationListItem.invitationId`, `CourseInvitationListItem.recipientKind`, `CourseInvitationListItem.studentDisplayName`, `CourseInvitationListItem.email`, `CourseInvitationListItem.status` (shown status), `CourseInvitationListItem.createdAt`, `CourseInvitationListItem.respondedAt` and `CourseInvitationListItem.invitedByDisplayName`, with the filter and paging rules from data-model.md "CourseInvitationListItem"; it maps the `status` filter with `InvitationValidity.StoredStatusesFor` and passes it to the repository, so `totalCount` and paging are exact (makes T063 pass)
- [X] T067 [US4] Create the `RevokeCourseInvitation` use case in src/EducationPlatform.Application/CourseInvitations/UseCases/Commands/RevokeCourseInvitation/, which calls `Revoke(now)` (makes T064 pass)
- [X] T068 [US4] Create `GetCourseInvitationsEndpoint` (`GET /api/courses/{id}/invitations`) and `RevokeCourseInvitationEndpoint` (`POST /api/courses/{id}/invitations/{invitationId}/revoke`, 204) in src/EducationPlatform.Api/Endpoints/CourseInvitations/, with tests in tests/EducationPlatform.UnitTests/Api/Endpoints/CourseInvitations/
- [X] T069 [US4] Revoke the course's Pending invitations through `GetPendingByCourseForUpdateAsync` before the save in src/EducationPlatform.Application/Courses/UseCases/Commands/UnpublishCourse/UnpublishCourseCommandHandler.cs and src/EducationPlatform.Application/Courses/UseCases/Commands/ArchiveCourse/ArchiveCourseCommandHandler.cs (research R5, 001 FR-019)
- [X] T070 [US4] Expire the course's Pending invitations before the save in src/EducationPlatform.Application/CourseSessions/UseCases/Commands/StartCourseSession/StartCourseSessionCommandHandler.cs (research R5, 003 FR-017; makes T065 pass)
- [X] T071 [US4] Add the SC-003 cases to tests/EducationPlatform.IntegrationTests/CourseInvitations/InvitationLifecycleTests.cs: after unpublish, archive or the first session start, every Pending invitation is Revoked or Expired in the same save, republishing doesn't restore them, enrolling with any of their tokens gets 409, and a send gets 409

### Frontend for User Story 4

- [X] T072 [P] [US4] Create frontend/education-platform-web/src/features/invitations/hooks/use-course-invitations.ts and add `useRevokeInvitation` to frontend/education-platform-web/src/features/invitations/hooks/use-invitation-mutations.ts
- [X] T073 [US4] Add the list to frontend/education-platform-web/src/features/invitations/components/InvitationsTab.tsx: recipient, shown status, dates, a status filter, paging, "Revoke" with a confirmation on Pending rows, and the "No invitations yet" state
- [X] T074 [US4] Add the US4 keys (statuses, filter, revoke) in en, ro and ru in frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: All four stories work on their own.

---

## Phase 7: Polish & Cross-Cutting Concerns

- [X] T075 [P] Check that no token or invited email is logged in the new handlers, endpoints or the email template model (search src/EducationPlatform.Application/CourseInvitations/, src/EducationPlatform.Api/Endpoints/CourseInvitations/ and the changed enroll handler for logging calls), and that `CourseInvitationEmail` is the only type that carries the plain token
- [X] T076 [P] Update specs/008-course-invitations/plan.md if anything changed during implementation, and specs/008-course-invitations/spec.md (Status, and an Implementation Notes section saying delivery through 009 and 011 is built, so R1's interim gaps for FR-010 and FR-011 are closed) and add a dated note under research R1 in specs/008-course-invitations/research.md
- [X] T077 [P] Mark the now-built dependencies in specs/003-course-sessions/spec.md (FR-017 no longer pending on 008), specs/002-enrollments/spec.md (FR-006d) and specs/001-course-management/spec.md (FR-019), without touching reviewer-owned checklist markers
- [X] T078 [P] (Platform) Add the invitation row to the "What users get" table in docs/notifications.md (in-app for registered students; email always, not optional) and the `CourseInvitation` email type to docs/email.md
- [X] T079 Run every command in the Commands section of specs/008-course-invitations/tasks.md and fix what fails
- [X] T080 Run quickstart.md §3–§9 against the local stack (Mailpit for the emails) and record the results in specs/008-course-invitations/spec.md

---

## Dependencies & Execution Order

### Phase dependencies

- **Setup (Phase 1)**: no dependencies.
- **Foundational (Phase 2)**: needs Phase 1. Blocks every story.
- **US1 (Phase 3)**: needs Phase 2. It creates the send handler, the email type and the Invitations tab.
- **US2 (Phase 4)**: needs US1's send handler (T030), endpoint (T031) and dialog (T036), because it
  extends them. The enroll change (T046–T048) needs only Phase 2.
- **US3 (Phase 5)**: needs Phase 2. Enrolling from "My invitations" needs the enroll change (T046).
  US3's end-to-end test needs US1, or seeded invitations.
- **US4 (Phase 6)**: needs Phase 2. The list goes into US1's tab (T037). T069–T071 need only Phase 2.
- **Polish (Phase 7)**: needs the stories that are in scope.

### Within each story

- Tests are written first and fail before their implementation task.
- Use case before endpoint; endpoint before the frontend that calls it (contract first, AGENTS.md).
- Translation tasks last in each story.

### Parallel opportunities

- T001–T003 together.
- In Phase 2: T004, T006, T010, T011, T012, T013 together; T019–T021 together once Phase 1 is done.
- US3's backend (T054–T058) and US4's backend (T063–T071) can run beside US1 once Phase 2 is done;
  they touch different folders.
- Frontend tasks marked [P] in a story can start once the contract is fixed, against mocked responses.

## Parallel Example: User Story 1

```text
Together: T022 (search tests), T023 (send tests), T024 (search integration tests)
Together: T025 (StudentOption + identity search), T028 (email record), T029 (templates)
Then: T026 → T027, and T030 → T031 → T032
Frontend together: T033, T034, T035, then T036 → T037 → T038
```

## Parallel Example: User Story 4

```text
Together: T063, T064, T065
Then: T066 → T067 → T068, and T069 → T070 → T071
Frontend: T072 → T073 → T074
```

---

## Implementation Strategy

### MVP first (US1–US3)

1. Phase 1 and Phase 2.
2. Phases 3–5 (US1–US3, all P1). US1 alone sends notifications that point to `/invitations` (built in
   US3) and emails whose `?invitation=` links do nothing until US2, so it shouldn't be released by
   itself.
3. **Stop and validate** with quickstart §3–§6.

### Incremental delivery

1. US1 → invite registered students.
2. US2 → invite by email, preview banner, enroll with a token.
3. US3 → "My invitations", enroll without a token, decline. With US1–US3, the P1 scope is complete.
4. US4 → track, revoke, and the same-save revoke and expire (SC-003).
5. Polish.

`InvitationValidity` (Phase 2) already treats invitations as Revoked or Expired when the course is
unpublished, archived or started, so no invitation is usable in those cases even before US4 adds the
stored status changes.

## Notes

- Commit only when asked.
- Never log, print or store a plain token; only `TokenHash` is stored.
- Don't change reviewer-owned checklist markers in `specs/008-course-invitations/checklists/`.
