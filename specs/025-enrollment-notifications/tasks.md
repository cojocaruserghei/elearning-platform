---

description: "Task list for 025 Enrollment Notifications for Teachers"
---

# Tasks: Enrollment Notifications for Teachers

**Input**: Design documents from `/specs/025-enrollment-notifications/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/student-enrolled-notification.md,
quickstart.md

**Tests**: Included. Constitution Principle VI asks for unit tests of handlers and services, and research R9
lists them; the frontend text and target get Vitest tests like the other notification types.

**Organization**: Tasks are grouped by user story. US1 (the teacher learns about a new student) is the MVP: one
in-app notification per enrollment, live. US2 (many students at once) adds combining within 5 minutes. US3
(email copies) adds the email sent when the 5-minute window closes. Backend agent: `src/`, `tests/`. Frontend
agent: `frontend/education-platform-web/`. The hand-off is contracts/student-enrolled-notification.md.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (US1, US2, US3)

## Path Conventions (EducationPlatform)

| Area | Path |
|------|------|
| Domain enum | `src/EducationPlatform.Domain/Enums/` |
| Notification application code | `src/EducationPlatform.Application/Notifications/` |
| Enroll use case | `src/EducationPlatform.Application/Enrollments/UseCases/Commands/EnrollStudent/` |
| Registration | `src/EducationPlatform.Infrastructure/Notifications/NotificationServiceCollectionExtensions.cs` |
| Email templates | `src/EducationPlatform.Infrastructure/Email/Templates/` |
| Backend tests | `tests/EducationPlatform.UnitTests/` |
| Frontend notifications | `frontend/education-platform-web/src/features/notifications/` |
| Translations | `frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json` |

---

## Phase 1: Setup

**Purpose**: the new type exists on both sides.

- [X] T001 Add `StudentEnrolled = 11` (data-model.md NotificationType.StudentEnrolled) with a summary comment "025: a student enrolled in the teacher's course" to `src/EducationPlatform.Domain/Enums/NotificationType.cs`
- [X] T002 [P] Add `'StudentEnrolled'` to the type list and a `StudentEnrolledPayload` interface with the fields of data-model.md StudentEnrolledPayload.courseId, StudentEnrolledPayload.courseTitle, StudentEnrolledPayload.count, StudentEnrolledPayload.latestStudentName and StudentEnrolledPayload.latestViaInvitation in `frontend/education-platform-web/src/features/notifications/types.ts`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: the payload and the notifier interface every story uses.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete.

- [X] T003 [P] Write `tests/EducationPlatform.UnitTests/Application/Notifications/StudentEnrolledPayloadTests.cs`: `Create` keeps the fields, sets `Count` to 1, cuts the name per data-model.md StudentEnrolledPayload.latestStudentName; JSON uses the camelCase names of the contract
- [X] T004 Create `src/EducationPlatform.Application/Notifications/Payloads/StudentEnrolledPayload.cs`: a sealed record with `Create(courseId, courseTitle, latestStudentName, latestViaInvitation)` following data-model.md StudentEnrolledPayload.courseId, StudentEnrolledPayload.courseTitle, StudentEnrolledPayload.count and StudentEnrolledPayload.latestViaInvitation, using `NotificationPayloads.CutRequired` for data-model.md StudentEnrolledPayload.latestStudentName with `IdentityRules.MaxDisplayNameLength`; an empty name stays empty, meaning "no name" (spec Edge Cases) (no `ICombinablePayload` yet, US2 adds it)
- [X] T005 [P] Create `src/EducationPlatform.Application/Notifications/Interfaces/IEnrollmentNotifier.cs` with `Task StudentEnrolledAsync(Course course, string studentName, bool viaInvitation, CancellationToken cancellationToken)`; document that callers pass a display name, never an email (FR-002)

**Checkpoint**: payload and interface ready; stories can start.

---

## Phase 3: User Story 1 - The teacher learns about a new student (Priority: P1) 🎯 MVP

**Goal**: every successful enrollment gives the course's teacher one live, in-app notification that opens the
Students tab.

**Independent Test**: quickstart S1, S2, S3 and S7: enroll as a student, see the teacher's notification arrive
live with the right wording, open it on the Students tab; failed attempts and other users get nothing.

### Tests for User Story 1

> Write these first and make sure they fail before the implementation.

- [X] T006 [P] [US1] Write `tests/EducationPlatform.UnitTests/Application/Notifications/EnrollmentNotifierTests.cs` (use `NotificationFakes`): publishes `StudentEnrolled` to the course's `TeacherId` only (data-model.md Notification.UserId, Notification.Type), with the payload of T004, `Email: null`, and no student or admin recipients (FR-008)
- [X] T007 [P] [US1] Extend `tests/EducationPlatform.UnitTests/Application/Enrollments/EnrollStudentCommandHandlerTests.cs`: the notifier is called once with the student's display name on a new enrollment and on enrolling again, before `SaveChangesAsync`; never on any `EnrollStudentError` path, including `AlreadyEnrolled` from `DuplicateEnrollmentException`; the account email is never passed (FR-007, SC-005)
- [X] T008 [P] [US1] Extend `tests/EducationPlatform.UnitTests/Application/Enrollments/EnrollStudentWithInvitationTests.cs`: accepting an invitation passes `viaInvitation: true`; a plain enrollment passes `false`
- [X] T009 [P] [US1] Add cases to `frontend/education-platform-web/src/features/notifications/notification-text.test.ts` (single enrollment and accepted invitation in en, ro and ru) and `notification-target.test.ts` (`/courses/{id}?tab=students`; no target without `courseId`)

### Implementation for User Story 1

- [X] T010 [US1] Create `src/EducationPlatform.Application/Notifications/Services/EnrollmentNotifier.cs` implementing `IEnrollmentNotifier`, shaped like `CourseContentNotifier`: one `NotificationRequest(NotificationType.StudentEnrolled, [course.TeacherId], StudentEnrolledPayload.Create(...), Email: null)` (research R2)
- [X] T011 [US1] Register `IEnrollmentNotifier` → `EnrollmentNotifier` next to `ICourseContentNotifier` in `src/EducationPlatform.Infrastructure/Notifications/NotificationServiceCollectionExtensions.cs`
- [X] T012 [US1] In `src/EducationPlatform.Application/Enrollments/UseCases/Commands/EnrollStudent/EnrollStudentCommandHandler.cs`: inject `IEnrollmentNotifier`; keep the student's `UserAccount` that `FindInvitationAsync` already loads (or load it once) and call `StudentEnrolledAsync(course, account?.DisplayName ?? "", invitation is not null, ...)`, never `Email` or `UserName` (FR-002) right before both `SaveChangesAsync` calls (research R1, R7); update the class summary with "025"
- [X] T013 [US1] Add the `StudentEnrolled` case to `frontend/education-platform-web/src/features/notifications/notification-text.ts`: title and body for a single enrollment and for an accepted invitation (`latestViaInvitation`), per the contract's "Display" table; an empty `latestStudentName` shows the translated "A student"
- [X] T014 [P] [US1] Add `StudentEnrolled` → `course('students')` in `frontend/education-platform-web/src/features/notifications/notification-target.ts` and a "user added" lucide icon in `notification-icons.ts`
- [X] T015 [P] [US1] Add `notifications.types.StudentEnrolled` keys (single and invitation wordings, and the "A student" fallback name) to `frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json` (CRLF, 2-space indent)

**Checkpoint**: US1 works alone: quickstart S1–S3 and S7 pass. Every enrollment gives its own notification.

---

## Phase 4: User Story 2 - Many students enroll at once (Priority: P2)

**Goal**: enrollments in one course within 5 minutes fold into one unread notification.

**Independent Test**: quickstart S4: three enrollments within 5 minutes give one updated notification; after
reading it, the next enrollment starts a new one; another course stays separate.

### Tests for User Story 2

- [X] T016 [P] [US2] Extend `StudentEnrolledPayloadTests.cs`: `CombineWith` adds the previous count (data-model.md StudentEnrolledPayload.count) and takes the new name and invitation flag; a missing or bad previous count counts as 0
- [X] T017 [P] [US2] Extend `EnrollmentNotifierTests.cs`: the request carries `CombineKey` `student-enrolled:{courseId}` (data-model.md Notification.CombineKey); two courses give two keys
- [X] T018 [P] [US2] Extend `notification-text.test.ts`: the combined wording with `count` 2 and 5 in en, ro and ru, with correct plural forms

### Implementation for User Story 2

- [X] T019 [US2] Make `StudentEnrolledPayload` implement `ICombinablePayload` in `src/EducationPlatform.Application/Notifications/Payloads/StudentEnrolledPayload.cs`, like `MaterialAddedPayload.CombineWith` (data-model.md StudentEnrolledPayload.count, StudentEnrolledPayload.latestStudentName, StudentEnrolledPayload.latestViaInvitation)
- [X] T020 [US2] Add `public static string StudentEnrolledCombineKey(Guid courseId)` and pass it as `CombineKey` in `src/EducationPlatform.Application/Notifications/Services/EnrollmentNotifier.cs` (the publisher's existing window, data-model.md Notification.CreatedAt and Notification.ReadAt, research R4)
- [X] T021 [US2] Add the combined wording (`count > 1`, others = count − 1) to `frontend/education-platform-web/src/features/notifications/notification-text.ts` and its plural keys (`_one`/`_other` in en; `_one`/`_few`/`_other` in ro; `_one`/`_few`/`_many`/`_other` in ru) to the three `translation.json` files

**Checkpoint**: US1 and US2 work: quickstart S4 passes.

---

## Phase 5: User Story 3 - The teacher controls the email copies (Priority: P2)

**Goal**: one email per notification, in the teacher's language, when its 5-minute window closes, only with email
notifications on.

**Independent Test**: quickstart S5: emails arrive in Mailpit after 5 minutes, one per combined notification,
none with email notifications off.

### Tests for User Story 3

- [X] T022 [P] [US3] Write `tests/EducationPlatform.UnitTests/Application/Notifications/SendStudentEnrolledEmailJobHandlerTests.cs`, mirroring `SendMaterialAddedEmailJobHandlerTests.cs`: queues one `StudentEnrolledEmail` from the final payload and saves; sends nothing when the notification is gone or of another type, the teacher is inactive, or email notifications are off
- [X] T023 [P] [US3] Extend `EnrollmentNotifierTests.cs`: the request has `AfterCombineWindow` creating `SendStudentEnrolledEmailJob` with the notification's ID and user ID (data-model.md SendStudentEnrolledEmailJob.NotificationId, SendStudentEnrolledEmailJob.UserId)
- [X] T024 [P] [US3] Extend `tests/EducationPlatform.UnitTests/Infrastructure/Email/EmailTemplateSetTests.cs`: `StudentEnrolled` is in `Catalog.MessageTypes`, and its en/ro/ru templates render the single, invitation and combined wordings with the Students tab link

### Implementation for User Story 3

- [X] T025 [P] [US3] Create `src/EducationPlatform.Application/Notifications/Emails/StudentEnrolledEmail.cs` (`IEmailMessage`, `TemplateName => "StudentEnrolled"`) with the fields of data-model.md StudentEnrolledEmail
- [X] T026 [US3] Create `src/EducationPlatform.Application/Notifications/Jobs/SendStudentEnrolledEmail/SendStudentEnrolledEmailJob.cs` (data-model.md SendStudentEnrolledEmailJob.NotificationId, SendStudentEnrolledEmailJob.UserId) and `SendStudentEnrolledEmailJobHandler.cs`, a copy of the material handler's logic for `StudentEnrolledPayload` (research R5)
- [X] T027 [US3] Pass `AfterCombineWindow: NotificationFollowUp.Of(notification => new SendStudentEnrolledEmailJob(notification.Id, notification.UserId))` in `src/EducationPlatform.Application/Notifications/Services/EnrollmentNotifier.cs`
- [X] T028 [US3] Register `services.AddJob<SendStudentEnrolledEmailJob, SendStudentEnrolledEmailJobHandler>(maxAttempts: 3)` in `src/EducationPlatform.Infrastructure/Notifications/NotificationServiceCollectionExtensions.cs`
- [X] T029 [P] [US3] Create `src/EducationPlatform.Infrastructure/Email/Templates/StudentEnrolled/{en,ro,ru}.{subject,txt,html}.liquid` (9 files) from the `MaterialAdded` templates: single, invitation and combined wordings, `{{ appUrl }}/courses/{{ courseId }}?tab=students` (research R6); check the project embeds them like the existing templates

**Checkpoint**: all three stories work: quickstart S5 passes.

---

## Phase 6: Polish & Quality Gates

- [X] T030 Run `dotnet format EducationPlatform.slnx --verify-no-changes`, `dotnet build EducationPlatform.slnx`, and the unit and architecture test projects; fix every failure
- [X] T031 [P] Run `npm run lint`, `npm run build` and `npm test` from `frontend/education-platform-web`; fix every failure
- [X] T032 Walk through quickstart S1–S7 with a teacher and students signed in by the user (live arrival within 5 seconds, combining, Mailpit emails after 5 minutes, en/ro/ru, no email addresses); record results and gaps under "Implementation notes" at the end of `specs/025-enrollment-notifications/tasks.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: none. T001 and T002 are independent.
- **Foundational (Phase 2)**: after T001. Blocks every story.
- **US1 (Phase 3)**: after Phase 2. The MVP.
- **US2 (Phase 4)**: after US1, because it extends the payload, notifier and text from US1.
- **US3 (Phase 5)**: after US1. It needs the combine key only to make "one email per window" meaningful, so run it
  after US2 when both are planned.
- **Polish (Phase 6)**: after all stories.

### Within Each User Story

- Tests first; they fail before the implementation.
- Backend: payload → notifier → registration → handler call.
- Frontend: types → text → target and translations.

### Parallel Opportunities

- Backend and frontend tracks run side by side from Phase 1 (T002, T009, T013–T015, T018, T021 are frontend).
- T003 and T005; T006–T009; T014 and T015; T016–T018; T022–T025 and T029.

## Parallel Example: User Story 1

```text
Task: "Write EnrollmentNotifierTests.cs"                           (T006)
Task: "Extend EnrollStudentCommandHandlerTests.cs"                 (T007)
Task: "Extend EnrollStudentWithInvitationTests.cs"                 (T008)
Task: "Add StudentEnrolled cases to notification-text/target tests" (T009)
```

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Phase 1 and Phase 2: the type, the payload, the interface.
2. Phase 3: notifier, handler call, frontend text and target.
3. **Stop and validate**: quickstart S1–S3 and S7. Teachers now hear about every new student.

### Incremental Delivery

1. Add US2: combining (quickstart S4).
2. Add US3: email copies (quickstart S5).
3. Polish: quality gates and the full quickstart.

## Notes

- Backend agent owns `src/` and `tests/`; Frontend agent owns `frontend/education-platform-web/` (AGENTS.md).
- No migration: the type is stored as an integer (research R3).
- New TS/TSX files: LF, 4-space indent, no semicolons, single quotes. C# per `.editorconfig` (CRLF).
- Translations: CRLF, 2-space indent, written with `json.dumps(ensure_ascii=False, indent=2)`; no NBSP characters.
- FR-010 (deletion after 180 days) needs no task: the existing 011 cleanup job removes notifications of every type.
- Commit only when the user asks.

## Implementation notes

**2026-12-09, T001–T032 done.**

- **Built in one pass**: US1–US3 share the payload, the notifier and the email job, so all three were written
  together, tests first, and checked as one.
- **Enroll handler (T012)**: `FindInvitationAsync` now also returns the `UserAccount` it already loads, so the
  teacher's notification adds no extra query. The notifier is called before both saves and gets
  `account?.DisplayName` only. A failed duplicate save drops the notification with the enrollment, and
  `NotificationPushInterceptor.SaveChangesFailed` clears the pending live push.
- **Payload (T004, T019)**: an empty or missing name stays empty ("no name"); the client and the email show
  "A student". `CombineWith` treats a missing, non-number or negative previous count as 0.
- **Wording**: Russian uses gender-neutral sentences ("Новый студент на курсе …: Ana") instead of past-tense verbs
  that need the student's gender. The emails keep the three wordings; the combined Russian email says
  "новые студенты (N)" to avoid plural forms in Liquid.
- **Existing tests touched**: `NotificationTests.Create_UndefinedType_Throws` used 11 as its undefined value; it
  now uses 12. `EnrollmentRepositoryTests` passes a no-op `IEnrollmentNotifier`.
- **Gates (T030, T031)**: `dotnet format --verify-no-changes` clean; solution build 0 warnings; unit tests
  2395/2395; architecture tests 26/26; `EnrollmentRepositoryTests` 5/5 (integration); `npm run lint` clean;
  `npm run build` OK; Vitest 645/645. The user's API was running and locks `src/EducationPlatform.Api/bin`, so
  the .NET builds used `--artifacts-path` in an ignored folder, removed afterwards.
- **T032**: the user restarted the API and tested the feature themselves (2026-12-09); no results were
  reported here, and the guided quickstart walk-through was cancelled.
