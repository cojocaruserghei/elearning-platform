---

description: "Task list for 029: student questions to the course teacher"
---

# Tasks: Student Questions to the Course Teacher

**Input**: Design documents from `/specs/029-student-questions/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md

**Tests**: Constitution Principle VI and research R16: unit tests for entities, services, handlers, validators and endpoints
(success path + each `Error` value), integration tests for the repository and the locks, Vitest for the frontend.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (US1 to US6)
- Include exact file paths in descriptions

## Path Conventions (EducationPlatform)

| Layer | Path |
|-------|------|
| Domain | `src/EducationPlatform.Domain/{Entities,Enums}/` |
| Application | `src/EducationPlatform.Application/Courses/Questions/{Models,Services,UseCases/{Commands,Queries}/<UseCase>}/` |
| Infrastructure | `src/EducationPlatform.Infrastructure/Persistence/{Configurations,Repositories,Migrations}/`, `DependencyInjection.cs` |
| Api | `src/EducationPlatform.Api/Endpoints/Questions/` (+ `DTO/`) |
| Unit tests | `tests/EducationPlatform.UnitTests/{Domain/Entities,Application/Courses/Questions,Api/Endpoints/Questions}/` |
| Integration tests | `tests/EducationPlatform.IntegrationTests/Courses/` |
| Frontend | `frontend/education-platform-web/src/{features/questions/{api,hooks,components},i18n/locales/{en,ro,ru}}/` |

A use case task creates Command or Query, Handler, Validator, Result and Error in its folder. An endpoint task creates the
endpoint and its DTOs and maps every `Error` value.

## Commands

```powershell
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj
dotnet format EducationPlatform.slnx --verify-no-changes
dotnet ef migrations add AddCourseQuestions --project src/EducationPlatform.Infrastructure --output-dir Persistence/Migrations
# frontend (from frontend/education-platform-web)
npm run lint
npm run build
npm test
```

---

## Phase 1: Setup

**Purpose**: Make sure the local environment can build and run the feature

- [X] T001 Start the local stack from the Aspire AppHost (src/EducationPlatform.AppHost) and confirm the `education-platform-db` user secret is set for `dotnet ef`
- [X] T002 Confirm the baseline is green: `dotnet build EducationPlatform.slnx`, unit and integration tests, and `npm run build` and `npm test` in frontend/education-platform-web

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: The two tables, the repository and the access check. They cover every story, so there is one migration.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

### Tests

- [X] T003 [P] Entity tests: `Ask`, `AddFollowUp`, `AddReply`, `Resolve` and `EnsureCanBeDeleted` for every row of the data-model.md "QuestionStatus" table; counters; the 20-in-a-row limit, not reset by `Resolve`; a message time never earlier than the last one; bad input throws; in tests/EducationPlatform.UnitTests/Domain/Entities/CourseQuestionTests.cs
- [X] T004 [P] Entity tests: student and reply length limits, trimming, `Correct` (sets `EditedAt`; same text changes nothing; throws for a student message) in tests/EducationPlatform.UnitTests/Domain/Entities/CourseQuestionMessageTests.cs
- [X] T005 [P] Value tests: one factory per kind sets only its own fields, cuts long names without splitting a character pair, refuses a negative time, in tests/EducationPlatform.UnitTests/Domain/Entities/QuestionSourceTests.cs
- [X] T006 [P] Access tests: owning teacher, other teacher, Active student, withdrawn student, not signed in, missing course; an Admin is neither; an Admin who owns the course with the Teacher role is the teacher; an owner with an enrollment is the teacher; in tests/EducationPlatform.UnitTests/Application/Courses/Questions/CourseQuestionAccessTests.cs

### Implementation

- [X] T007 [P] Add `QuestionStatus` and `QuestionSourceKind` with the values in data-model.md `CourseQuestion.Status` and data-model.md `QuestionSource.Kind`, in src/EducationPlatform.Domain/Enums/QuestionStatus.cs and src/EducationPlatform.Domain/Enums/QuestionSourceKind.cs
- [X] T008 Create the owned value `QuestionSource` with its four factories, per data-model.md `QuestionSource.Kind`, data-model.md `QuestionSource.ItemId`, data-model.md `QuestionSource.Title`, data-model.md `QuestionSource.TimeSeconds`, data-model.md `QuestionSource.ClassroomId`, data-model.md `QuestionSource.SenderName` and data-model.md `QuestionSource.Excerpt`, in src/EducationPlatform.Domain/Entities/QuestionSource.cs (depends on T007)
- [X] T009 [P] Create `CourseQuestionMessage` (created only by `CourseQuestion`; `Correct`) per data-model.md `CourseQuestionMessage.Id`, data-model.md `CourseQuestionMessage.QuestionId`, data-model.md `CourseQuestionMessage.AuthorId`, data-model.md `CourseQuestionMessage.IsReply`, data-model.md `CourseQuestionMessage.Text`, data-model.md `CourseQuestionMessage.SentAt` and data-model.md `CourseQuestionMessage.EditedAt`, in src/EducationPlatform.Domain/Entities/CourseQuestionMessage.cs
- [X] T010 Create `CourseQuestion` with its constants and the methods of data-model.md "CourseQuestion", each message method returning the new message (research R1), per data-model.md `CourseQuestion.Id`, data-model.md `CourseQuestion.CourseId`, data-model.md `CourseQuestion.StudentId`, data-model.md `CourseQuestion.Status`, data-model.md `CourseQuestion.Source`, data-model.md `CourseQuestion.CreatedAt`, data-model.md `CourseQuestion.LastMessageAt`, data-model.md `CourseQuestion.LastMessageId`, data-model.md `CourseQuestion.WaitingSince`, data-model.md `CourseQuestion.MessageCount`, data-model.md `CourseQuestion.StudentMessagesInRow` and data-model.md `CourseQuestion.HasReply`, in src/EducationPlatform.Domain/Entities/CourseQuestion.cs (depends on T008, T009)
- [X] T011 Add `CourseQuestionConfiguration` (owned source columns, both indexes, both check constraints, restricted keys) and `CourseQuestionMessageConfiguration` (index, cascade from the question, restricted author key) per the tables in data-model.md, in src/EducationPlatform.Infrastructure/Persistence/Configurations/CourseQuestionConfiguration.cs and src/EducationPlatform.Infrastructure/Persistence/Configurations/CourseQuestionMessageConfiguration.cs, and two `DbSet`s in src/EducationPlatform.Infrastructure/Persistence/EducationPlatformDbContext.cs (depends on T010)
- [X] T012 Create the migration `AddCourseQuestions` in src/EducationPlatform.Infrastructure/Persistence/Migrations/ and check that it only adds the two tables with their indexes, keys and checks (depends on T011)
- [X] T013 Add the read models `QuestionListItem` and `QuestionConversation` (data-model.md "Read models") in src/EducationPlatform.Application/Courses/Questions/Models/QuestionListItem.cs and src/EducationPlatform.Application/Courses/Questions/Models/QuestionConversation.cs (depends on T010)
- [X] T014 Declare `ICourseQuestionRepository` in src/EducationPlatform.Application/Courses/Interfaces/ICourseQuestionRepository.cs: add question, add message, get by ID in a course, get for update, get one message, lock a student's questions in a course, count their waiting questions, student page, teacher page with an optional status, waiting number, messages before a message, remove (research R4, R5, R10; depends on T013)
- [X] T015 Implement `CourseQuestionRepository` in src/EducationPlatform.Infrastructure/Persistence/Repositories/CourseQuestionRepository.cs: `FOR UPDATE` and `pg_advisory_xact_lock` only inside a transaction, as `ReserveQuotaAsync` checks; the orders and the `Waiting` filter of research R10; names from one query a page; register it in src/EducationPlatform.Infrastructure/DependencyInjection.cs (depends on T011, T014)
- [X] T016 Integration tests: saving and reading each kind of source and no source; student and teacher order; filter and waiting number with a withdrawn student; messages before a message and `hasEarlier`; the cascade on delete; in tests/EducationPlatform.IntegrationTests/Courses/CourseQuestionRepositoryTests.cs (depends on T012, T015)
- [X] T017 Create `CourseQuestionAccess` (teacher, student or neither; never reads the Admin role; research R3) in src/EducationPlatform.Application/Courses/Questions/Services/CourseQuestionAccess.cs and register it in src/EducationPlatform.Infrastructure/DependencyInjection.cs (after T015, same file)
- [X] T018 [P] Create `QuestionProblems` (`ProblemDetails` with `extensions.error`; one shared `NotFound` body) in src/EducationPlatform.Api/Endpoints/Questions/QuestionProblems.cs, and the shared `QuestionResponse`, `QuestionSourceResponse` and `QuestionMessageResponse` in src/EducationPlatform.Api/Endpoints/Questions/DTO/ (contracts/questions-api.md "Shapes")

**Checkpoint**: the solution builds; unit, architecture and integration tests pass; the migration applies

---

## Phase 3: User Story 1 - A student asks the teacher a question and reads the answer (Priority: P1) 🎯 MVP

**Goal**: A student asks in an enrolled Published course, the teacher replies, the student reads the reply.

**Independent Test**: quickstart S1.

### Tests for User Story 1

- [X] T019 [P] [US1] `AskQuestion` handler and validator tests: success inside a transaction after the lock; `NotFound`; `NotEnrolled` only in a Published course; `CourseNotPublished`; `TooManyWaiting` at 20; nothing added on failure; in tests/EducationPlatform.UnitTests/Application/Courses/Questions/AskQuestionCommandHandlerTests.cs and AskQuestionCommandValidatorTests.cs
- [X] T020 [P] [US1] `SendReply` handler and validator tests: success; `NotFound` (a student, a question of another course); `CourseArchived`; `StudentNotEnrolled`; allowed in Draft; in tests/EducationPlatform.UnitTests/Application/Courses/Questions/SendReplyCommandHandlerTests.cs and SendReplyCommandValidatorTests.cs
- [X] T021 [P] [US1] Query tests: a student gets only their own and no waiting number; a teacher gets all with the number and names; `NotFound`; a `before` of another question gives `InvalidBefore`; in tests/EducationPlatform.UnitTests/Application/Courses/Questions/GetCourseQuestionsQueryHandlerTests.cs and GetQuestionMessagesQueryHandlerTests.cs
- [X] T022 [P] [US1] Endpoint tests for sections 1, 2, 3 and 5 of contracts/questions-api.md (statuses, error codes, `Location`) in tests/EducationPlatform.UnitTests/Api/Endpoints/Questions/AskQuestionEndpointTests.cs, GetCourseQuestionsEndpointTests.cs, GetQuestionMessagesEndpointTests.cs and SendReplyEndpointTests.cs
- [X] T023 [P] [US1] Integration test: with 19 waiting questions, two asks at once leave exactly 20; in tests/EducationPlatform.IntegrationTests/Courses/QuestionConcurrencyTests.cs

### Implementation for User Story 1

- [X] T024 [P] [US1] Create the `AskQuestion` use case without a source (checks in the order of data-model.md "Who can do what"; transaction and student lock, research R5) in src/EducationPlatform.Application/Courses/Questions/UseCases/Commands/AskQuestion/
- [X] T025 [P] [US1] Create the `SendReply` use case (transaction with `GetForUpdateAsync`, research R4) in src/EducationPlatform.Application/Courses/Questions/UseCases/Commands/SendReply/
- [X] T026 [P] [US1] Create the `GetCourseQuestions` query in src/EducationPlatform.Application/Courses/Questions/UseCases/Queries/GetCourseQuestions/
- [X] T027 [P] [US1] Create the `GetQuestionMessages` query (50 newest or before a message; author names in one lookup) in src/EducationPlatform.Application/Courses/Questions/UseCases/Queries/GetQuestionMessages/
- [X] T028 [US1] Add the four endpoints (policy `AuthenticatedUser`) in src/EducationPlatform.Api/Endpoints/Questions/AskQuestionEndpoint.cs, GetCourseQuestionsEndpoint.cs, GetQuestionMessagesEndpoint.cs and SendReplyEndpoint.cs (contracts/questions-api.md §1, §2, §3, §5; depends on T018, T024–T027)

### Frontend for User Story 1

- [X] T029 [US1] Add the types of contracts/questions-api.md in frontend/education-platform-web/src/features/questions/types.ts and the four calls in frontend/education-platform-web/src/features/questions/api/questions-api.ts (after T028)
- [X] T030 [US1] Add query keys per course, the list and conversation queries ("Show earlier" through `before`; `refetchOnWindowFocus: true`, because the app's default is off, research R14) in frontend/education-platform-web/src/features/questions/hooks/use-questions.ts, and ask and reply in frontend/education-platform-web/src/features/questions/hooks/use-question-mutations.ts (refresh the list and the conversation; depends on T029)
- [X] T031 [P] [US1] Add `question-actions.ts` (the rules of contracts/questions-ui.md "Conversation" item 4 and the reasons writing is off) and `question-errors.ts` (error code to translation key) with tests question-actions.test.ts and question-errors.test.ts in frontend/education-platform-web/src/features/questions/
- [X] T032 [P] [US1] Create `QuestionStatusBadge.tsx` and `QuestionList.tsx` (contracts/questions-ui.md "Student: list" and "Teacher: list" items 2 and 3: student name or "A student", "No longer enrolled" (FR-023), loading, empty, error with Retry, pages) in frontend/education-platform-web/src/features/questions/components/
- [X] T033 [US1] Create `QuestionConversation.tsx` (messages oldest first, plain text with line breaks, "Show earlier", box with counter, one send at a time, the note on why writing is off, "A student" and "Teacher" for missing names; new messages announced, focus kept in the box, errors linked to it) per contracts/questions-ui.md "Conversation" and "Keyboard and screen readers", in frontend/education-platform-web/src/features/questions/components/ (depends on T030, T031)
- [X] T034 [US1] Create `AskQuestionForm.tsx` (text, counter, kept on failure; errors announced and linked to their field) per contracts/questions-ui.md "Student: ask form" items 1 and 4 and "Keyboard and screen readers", in frontend/education-platform-web/src/features/questions/components/ (depends on T030, T031)
- [X] T035 [US1] Create `StudentQuestionsSection.tsx` and `QuestionsTab.tsx` with `?question=` and the note on why asking is off (contracts/questions-ui.md "Where the tab is", "Student: list" item 1) in frontend/education-platform-web/src/features/questions/components/ (depends on T032–T034)
- [X] T036 [US1] Add the Questions tab after FAQ with the student's total to frontend/education-platform-web/src/features/courses/enrolled-course.ts, frontend/education-platform-web/src/features/courses/components/enrolled/EnrolledCourseTabs.tsx and EnrolledCourseView.tsx, dropping `question` on another tab, and update enrolled-course.test.ts, EnrolledCourseTabs.test.tsx and EnrolledCourseView.test.tsx (depends on T035)
- [X] T037 [US1] Add the Questions tab after FAQ, shown only when the viewer is the course's teacher, with the waiting number (hidden at 0), to frontend/education-platform-web/src/features/courses/components/CourseManagementView.tsx (depends on T035)
- [X] T038 [P] [US1] Vitest: ask, failed ask keeps the text, reply, "Show earlier", double click sends once; after sending the box is empty and focused and the message is announced; errors are linked to their field; in frontend/education-platform-web/src/features/questions/components/AskQuestionForm.test.tsx and QuestionConversation.test.tsx
- [X] T039 [US1] Add the `questions.*` keys of this story and both tab names to frontend/education-platform-web/src/i18n/locales/en/translation.json, ro/translation.json and ru/translation.json

**Checkpoint**: quickstart S1 passes. Don't release before Phase 4: the privacy checks belong to the first release

---

## Phase 4: User Story 2 - Questions stay private (Priority: P1) 🎯 MVP

**Goal**: Only the student who asked and the course's current teacher can read a question or learn that it exists.

**Independent Test**: quickstart S2.

### Tests for User Story 2

- [X] T040 [P] [US2] Privacy matrix: every operation so far called as each person in SC-003; only the two allowed succeed and all others get the same `NotFound` as for a made-up ID, except asking in a Published course, which gives `NotEnrolled`; in tests/EducationPlatform.UnitTests/Application/Courses/Questions/QuestionPrivacyTests.cs
- [X] T041 [P] [US2] Integration test: after the course's teacher changes, the new teacher reads and replies to earlier questions, the former teacher gets nothing, and earlier replies keep their author; in tests/EducationPlatform.IntegrationTests/Courses/QuestionTeacherChangeTests.cs
- [X] T042 [P] [US2] Vitest: an Admin has no Questions tab, `?tab=questions` opens Details and no question request is sent; an Admin who is the course's teacher has the tab; in frontend/education-platform-web/src/features/courses/components/CourseManagementView.test.tsx (new)

### Implementation for User Story 2

- [X] T043 [US2] Fix whatever T040 and T041 find in src/EducationPlatform.Application/Courses/Questions/ and src/EducationPlatform.Api/Endpoints/Questions/QuestionProblems.cs; check that no handler uses `CourseContentAccess` or reads the Admin role (plan.md "Points to Watch")
- [X] T044 [P] [US2] Show the privacy note (FR-018) in frontend/education-platform-web/src/features/questions/components/AskQuestionForm.tsx, with a test in AskQuestionForm.test.tsx
- [X] T045 [US2] On 404 while sending, load the course and enrollment again and show "You no longer own this course", "You're no longer enrolled in this course" or "This question is no longer available" (contracts/questions-ui.md "Failures") in frontend/education-platform-web/src/features/questions/hooks/use-question-mutations.ts and frontend/education-platform-web/src/features/questions/components/QuestionConversation.tsx
- [X] T046 [US2] Add the privacy note and these messages to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json (after T039)

**Checkpoint**: quickstart S1, S2 and S7 pass for asking and replying. This is the first version that can be released

---

## Phase 5: User Story 3 - A student points to what the question is about (Priority: P2)

**Goal**: A question can carry a recording (with a time), a document, an FAQ entry or a chat message, and opens it.

**Independent Test**: quickstart S3.

### Tests for User Story 3

- [X] T047 [P] [US3] Resolver tests: each kind's snapshot; wrong course, not Ready, not Clean, missing, no chat access or blocked gives `InvalidSource`; a time after the end gives `InvalidSourceTime`; a message with only a document; in tests/EducationPlatform.UnitTests/Application/Courses/Questions/QuestionSourceResolverTests.cs
- [X] T048 [P] [US3] Chat history tests: `messageId` returns the page that contains it; an unknown one is ignored; access is unchanged; in tests/EducationPlatform.UnitTests/Application/LiveClassrooms/ClassroomQueryHandlerTests.cs, and the position query in tests/EducationPlatform.IntegrationTests/LiveClassrooms/ClassroomMessageRepositoryTests.cs
- [X] T049 [P] [US3] Extend the ask tests with a source (validator rules of contracts/questions-api.md §1, both source errors) in tests/EducationPlatform.UnitTests/Application/Courses/Questions/AskQuestionCommandHandlerTests.cs, AskQuestionCommandValidatorTests.cs and tests/EducationPlatform.UnitTests/Api/Endpoints/Questions/AskQuestionEndpointTests.cs
- [X] T050 [P] [US3] Integration tests: `available` per kind before and after the item is deleted, with the stored names unchanged, in tests/EducationPlatform.IntegrationTests/Courses/CourseQuestionRepositoryTests.cs

### Implementation for User Story 3

- [X] T051 [P] [US3] Add "one message by ID" and "position of a message in its classroom" to src/EducationPlatform.Application/LiveClassrooms/Interfaces/IClassroomMessageRepository.cs and src/EducationPlatform.Infrastructure/Persistence/Repositories/ClassroomMessageRepository.cs
- [X] T052 [US3] Add the optional `MessageId` to src/EducationPlatform.Application/LiveClassrooms/UseCases/Queries/GetClassroomChatHistory/, src/EducationPlatform.Api/Endpoints/LiveClassrooms/DTO/GetClassroomChatHistoryRequest.cs and GetClassroomChatHistoryEndpoint.cs (contracts/questions-api.md §9; depends on T051)
- [X] T053 [US3] Create `QuestionSourceResolver` (research R7 table) in src/EducationPlatform.Application/Courses/Questions/Services/QuestionSourceResolver.cs and register it in src/EducationPlatform.Infrastructure/DependencyInjection.cs (depends on T051)
- [X] T054 [US3] Accept the source in src/EducationPlatform.Application/Courses/Questions/UseCases/Commands/AskQuestion/ and src/EducationPlatform.Api/Endpoints/Questions/AskQuestionEndpoint.cs with its request DTO (depends on T053)
- [X] T055 [US3] Fill `available` with one query per kind on the page in src/EducationPlatform.Infrastructure/Persistence/Repositories/CourseQuestionRepository.cs (research R7)

### Frontend for User Story 3

- [X] T056 [P] [US3] Add `recording-time.ts` (read `m:ss` and `h:mm:ss`, check the length) with recording-time.test.ts in frontend/education-platform-web/src/features/questions/
- [X] T057 [P] [US3] Start at `?t=`: `startAt` in frontend/education-platform-web/src/features/recordings/components/RecordingPlayer.tsx, also after a link refresh, and read it in frontend/education-platform-web/src/pages/RecordingPage.tsx; tests in RecordingPlayer.test.tsx
- [X] T058 [P] [US3] Open and scroll to `?item=` in frontend/education-platform-web/src/features/faq/components/FaqAccordion.tsx, FaqSection.tsx and FaqTab.tsx; tests in FaqSection.test.tsx and FaqTab.test.tsx
- [X] T059 [US3] Open `?message=`: `messageId` in frontend/education-platform-web/src/features/classroom/api/classroom-api.ts, a marked message in frontend/education-platform-web/src/features/classroom/components/ChatMessageItem.tsx, and the returned page with scrolling in frontend/education-platform-web/src/pages/SessionChatPage.tsx; tests in frontend/education-platform-web/src/pages/SessionChatPage.test.tsx (new; after T052)
- [X] T060 [US3] Create `SourcePicker.tsx` and `ChatMessagePicker.tsx` (contracts/questions-ui.md "Student: ask form" item 2 and "Keyboard and screen readers", with the existing hooks and usable with the keyboard alone) in frontend/education-platform-web/src/features/questions/components/, with SourcePicker.test.tsx, and use them in AskQuestionForm.tsx (depends on T056)
- [X] T061 [US3] Create `QuestionSourceLink.tsx` (research R8 targets; "No longer available" as plain text) with a test in frontend/education-platform-web/src/features/questions/components/ and show it in QuestionList.tsx and QuestionConversation.tsx
- [X] T062 [US3] Add the source, time and picker keys to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: quickstart S3 passes

---

## Phase 6: User Story 4 - The student and the teacher continue the conversation (Priority: P2)

**Goal**: Follow-ups, further replies and marking a question resolved.

**Independent Test**: quickstart S4.

### Tests for User Story 4

- [X] T063 [P] [US4] `SendFollowUp` handler, validator and endpoint tests (success from each state; `NotFound` for the teacher and other students; `CourseNotPublished`; `TooManyInRow`) in tests/EducationPlatform.UnitTests/Application/Courses/Questions/SendFollowUpCommandHandlerTests.cs, SendFollowUpCommandValidatorTests.cs and tests/EducationPlatform.UnitTests/Api/Endpoints/Questions/SendFollowUpEndpointTests.cs
- [X] T064 [P] [US4] `ResolveQuestion` handler, validator and endpoint tests (student and teacher; already resolved, also with an older `lastMessageId`; `NewMessage`; `CourseArchived`; `StudentNotEnrolled`; allowed in Draft) in tests/EducationPlatform.UnitTests/Application/Courses/Questions/ResolveQuestionCommandHandlerTests.cs, ResolveQuestionCommandValidatorTests.cs and tests/EducationPlatform.UnitTests/Api/Endpoints/Questions/ResolveQuestionEndpointTests.cs
- [X] T065 [P] [US4] Integration test: a follow-up and a reply at once are both kept, in order, and the last one decides the state, in tests/EducationPlatform.IntegrationTests/Courses/QuestionConcurrencyTests.cs
- [X] T066 [P] [US4] Add both operations to the privacy matrix in tests/EducationPlatform.UnitTests/Application/Courses/Questions/QuestionPrivacyTests.cs

### Implementation for User Story 4

- [X] T067 [P] [US4] Create the `SendFollowUp` use case in src/EducationPlatform.Application/Courses/Questions/UseCases/Commands/SendFollowUp/ and `POST .../follow-ups` in src/EducationPlatform.Api/Endpoints/Questions/SendFollowUpEndpoint.cs (contracts/questions-api.md §4)
- [X] T068 [P] [US4] Create the `ResolveQuestion` use case (research R6) in src/EducationPlatform.Application/Courses/Questions/UseCases/Commands/ResolveQuestion/ and `POST .../resolve` in src/EducationPlatform.Api/Endpoints/Questions/ResolveQuestionEndpoint.cs (contracts/questions-api.md §7)
- [X] T069 [US4] Add both calls and mutations in frontend/education-platform-web/src/features/questions/api/questions-api.ts and hooks/use-question-mutations.ts; on `NewMessage` load the conversation again (after T067, T068)
- [X] T070 [US4] Let the student write follow-ups and both mark as resolved in frontend/education-platform-web/src/features/questions/components/QuestionConversation.tsx; tests for the box, the action and `NewMessage` in QuestionConversation.test.tsx (depends on T069)
- [X] T071 [US4] Add the state filter and its empty texts to frontend/education-platform-web/src/features/questions/components/QuestionsTab.tsx, with QuestionsTab.test.tsx (new)
- [X] T072 [US4] Add the follow-up, resolve, filter and limit keys to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: quickstart S4 passes

---

## Phase 7: User Story 5 - Both sides learn about new messages (Priority: P2)

**Goal**: Live, in-app and email notifications for student messages and replies, combined within 5 minutes.

**Independent Test**: quickstart S5 and S8.

### Tests for User Story 5

- [X] T073 [P] [US5] Payload tests (counts add up, latest values win, broken or missing count) in tests/EducationPlatform.UnitTests/Application/Notifications/StudentQuestionPayloadTests.cs and QuestionAnsweredPayloadTests.cs
- [X] T074 [P] [US5] Notifier tests (recipient, combine key, no email at publish, follow-up job, no message text in the payload; an Admin who is the course's teacher is notified as the teacher, no other Admin is) in tests/EducationPlatform.UnitTests/Application/Notifications/QuestionNotifierTests.cs
- [X] T075 [P] [US5] Email job tests (preference on and off, notification gone, deactivated recipient, combined count; nothing sent to a former teacher, to a student without an Active enrollment, or when the latest question was deleted and none is waiting) in tests/EducationPlatform.UnitTests/Application/Notifications/SendStudentQuestionEmailJobHandlerTests.cs and SendQuestionAnsweredEmailJobHandlerTests.cs
- [X] T076 [P] [US5] Extend the ask, follow-up and reply handler tests: notifier called once before the save on success, never on failure; resolving never notifies; in tests/EducationPlatform.UnitTests/Application/Courses/Questions/
- [X] T077 [P] [US5] Add both template sets to tests/EducationPlatform.UnitTests/Infrastructure/Email/EmailTemplateSetTests.cs

### Implementation for User Story 5

- [X] T078 [P] [US5] Add `StudentQuestion` and `QuestionAnswered` with the numbers in data-model.md "Notifications" to src/EducationPlatform.Domain/Enums/NotificationType.cs
- [X] T079 [P] [US5] Add `StudentQuestionPayload` per data-model.md `StudentQuestionPayload.courseId`, data-model.md `StudentQuestionPayload.courseTitle`, data-model.md `StudentQuestionPayload.count`, data-model.md `StudentQuestionPayload.latestStudentName`, data-model.md `StudentQuestionPayload.latestIsFollowUp` and data-model.md `StudentQuestionPayload.latestQuestionId`, and `QuestionAnsweredPayload` per data-model.md `QuestionAnsweredPayload.courseId`, data-model.md `QuestionAnsweredPayload.courseTitle`, data-model.md `QuestionAnsweredPayload.questionId` and data-model.md `QuestionAnsweredPayload.count`, in src/EducationPlatform.Application/Notifications/Payloads/StudentQuestionPayload.cs and QuestionAnsweredPayload.cs
- [X] T080 [P] [US5] Add the email models `StudentQuestionEmail` and `QuestionAnsweredEmail` in src/EducationPlatform.Application/Notifications/Emails/ and the templates src/EducationPlatform.Infrastructure/Email/Templates/StudentQuestion/{en,ro,ru}.{subject,txt,html}.liquid and src/EducationPlatform.Infrastructure/Email/Templates/QuestionAnswered/{en,ro,ru}.{subject,txt,html}.liquid, modelled on StudentEnrolled (contracts/notifications.md "Email")
- [X] T081 [US5] Create both email jobs in src/EducationPlatform.Application/Notifications/Jobs/SendStudentQuestionEmail/ and src/EducationPlatform.Application/Notifications/Jobs/SendQuestionAnsweredEmail/, with the access check of contracts/notifications.md "Email" that the 025 job doesn't have (FR-029; depends on T078–T080)
- [X] T082 [US5] Create `IQuestionNotifier` in src/EducationPlatform.Application/Notifications/Interfaces/IQuestionNotifier.cs and `QuestionNotifier` in src/EducationPlatform.Application/Notifications/Services/QuestionNotifier.cs; register it and both jobs (3 attempts) in src/EducationPlatform.Infrastructure/Notifications/NotificationServiceCollectionExtensions.cs (depends on T081)
- [X] T083 [US5] Call the notifier before the save in the `AskQuestion`, `SendFollowUp` and `SendReply` handlers in src/EducationPlatform.Application/Courses/Questions/UseCases/Commands/; pass the display name only, never the email address or user name (depends on T082)
- [X] T084 [P] [US5] Add both types in frontend/education-platform-web/src/features/notifications/types.ts, notification-text.ts, notification-target.ts and notification-icons.ts, with tests in notification-text.test.ts and notification-target.test.ts (contracts/notifications.md)
- [X] T085 [US5] Invalidate the course's question queries when either type arrives in frontend/education-platform-web/src/features/notifications/realtime/NotificationsRealtimeProvider.tsx, with a test in NotificationsRealtimeProvider.test.tsx (research R14; depends on T084)
- [X] T086 [US5] Add the notification keys with plural forms to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: quickstart S5 and S8 pass

---

## Phase 8: User Story 6 - Fixing mistakes (Priority: P3)

**Goal**: A student deletes a question without a reply; a teacher corrects their own reply.

**Independent Test**: quickstart S6.

### Tests for User Story 6

- [X] T087 [P] [US6] `DeleteQuestion` handler and endpoint tests (success; `NotFound` for the teacher; `HasReply`; `CourseArchived`; allowed when resolved without a reply; no notification) in tests/EducationPlatform.UnitTests/Application/Courses/Questions/DeleteQuestionCommandHandlerTests.cs and tests/EducationPlatform.UnitTests/Api/Endpoints/Questions/DeleteQuestionEndpointTests.cs
- [X] T088 [P] [US6] `CorrectReply` handler, validator and endpoint tests (success leaves the state; `NotYourReply`; `NotFound` for a student message; `CourseArchived`; `StudentNotEnrolled`; no notification) in tests/EducationPlatform.UnitTests/Application/Courses/Questions/CorrectReplyCommandHandlerTests.cs, CorrectReplyCommandValidatorTests.cs and tests/EducationPlatform.UnitTests/Api/Endpoints/Questions/CorrectReplyEndpointTests.cs
- [X] T089 [P] [US6] Integration test: a reply racing a delete ends in exactly one of the two outcomes of BR-002 and never in an unexpected error, in tests/EducationPlatform.IntegrationTests/Courses/QuestionConcurrencyTests.cs
- [X] T090 [P] [US6] Add both operations to the privacy matrix in tests/EducationPlatform.UnitTests/Application/Courses/Questions/QuestionPrivacyTests.cs

### Implementation for User Story 6

- [X] T091 [P] [US6] Create the `DeleteQuestion` use case in src/EducationPlatform.Application/Courses/Questions/UseCases/Commands/DeleteQuestion/ and the `DELETE` endpoint in src/EducationPlatform.Api/Endpoints/Questions/DeleteQuestionEndpoint.cs (contracts/questions-api.md §8)
- [X] T092 [P] [US6] Create the `CorrectReply` use case in src/EducationPlatform.Application/Courses/Questions/UseCases/Commands/CorrectReply/ and the `PUT` endpoint in src/EducationPlatform.Api/Endpoints/Questions/CorrectReplyEndpoint.cs (contracts/questions-api.md §6)
- [X] T093 [US6] Add both calls and mutations in frontend/education-platform-web/src/features/questions/api/questions-api.ts and hooks/use-question-mutations.ts (after T091, T092)
- [X] T094 [US6] Add delete with confirmation (back to the list) and correcting an own reply with the "Edited" mark to frontend/education-platform-web/src/features/questions/components/QuestionConversation.tsx, with tests in QuestionConversation.test.tsx (depends on T093)
- [X] T095 [US6] Add the delete, correct and "Edited" keys to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: all user stories work; quickstart S6 passes

---

## Phase 9: Polish & Quality Gates

**Purpose**: Make sure the feature passes every gate in the constitution

- [X] T096 `dotnet format EducationPlatform.slnx --verify-no-changes` (pre-commit gate)
- [X] T097 `dotnet build EducationPlatform.slnx`, unit tests and integration tests (pre-push gate)
- [X] T098 Architecture tests: `dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj`
- [X] T099 [P] `npm run lint`, `npm run build` and `npm test` in frontend/education-platform-web
- [X] T100 [P] Check that every new key exists in en, ro and ru with its plural forms in frontend/education-platform-web/src/i18n/locales/
- [X] T101 Run specs/029-student-questions/quickstart.md S1 to S9 against the running stack, including the search for the marker texts (S8) and the keyboard check (S9)
- [X] T102 [P] Point to 029 for the new Questions tab in specs/021-student-course-view/spec.md FR-006 and for the tab in specs/007-course-management-ui/spec.md

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: no dependencies
- **Foundational (Phase 2)**: depends on Setup; BLOCKS all user stories
- **US1 (Phase 3)**: depends on Foundational
- **US2 (Phase 4)**: depends on US1 (it checks and completes US1's operations)
- **US3 (Phase 5)**: depends on US1
- **US4 (Phase 6)**: depends on US1
- **US5 (Phase 7)**: depends on US1; T083 also edits US4's follow-up handler, so US4 comes first
- **US6 (Phase 8)**: depends on US1
- **Polish (Phase 9)**: depends on all stories

```text
Setup → Foundational → US1 → US2 (first release)
                        ├──→ US3
                        ├──→ US4 → US5
                        └──→ US6
```

US3, US4 and US6 touch the same frontend files (`QuestionConversation.tsx`, `use-question-mutations.ts`, the three
translation files) and test files (`QuestionConcurrencyTests.cs`, `QuestionPrivacyTests.cs`). Their backend work can run
side by side; their frontend work goes one story after another.

### Within Each User Story

- Tests written first and failing before implementation
- Domain → Application → Infrastructure → Api endpoint → Frontend

### Parallel Opportunities

- Phase 2: T003 to T006 together; T007 and T009 together; T017 and T018 together after T015
- US1: T019 to T023; T024 to T027; T031 with T032
- US2: T040 to T042
- US3: T047 to T050; T056 to T058
- US4: T063 to T066; T067 with T068
- US5: T073 to T077; T078 to T080; T084 beside the backend
- US6: T087 to T090; T091 with T092

### Parallel Example: User Story 1

```text
Task: "T024 Create the AskQuestion use case"
Task: "T025 Create the SendReply use case"
Task: "T026 Create the GetCourseQuestions query"
Task: "T027 Create the GetQuestionMessages query"
```

### Parallel Example: User Story 3

```text
Task: "T056 Add recording-time.ts"
Task: "T057 Start a recording at ?t="
Task: "T058 Open an FAQ entry at ?item="
```

---

## Implementation Strategy

### MVP First (User Stories 1 and 2)

1. Phase 1: Setup
2. Phase 2: Foundational
3. Phase 3: User Story 1
4. Phase 4: User Story 2
5. **STOP and VALIDATE**: quickstart S1, S2 and S7. US1 isn't released alone, because a question shown to the wrong person
   can't be made private again

### Incremental Delivery

1. US1 + US2 → ask, answer, private (MVP)
2. US3 → sources
3. US4 → conversation and resolving. In the MVP the student's follow-up box isn't shown
4. US5 → notifications and emails
5. US6 → deleting and correcting
6. Polish

---

## Notes

- [P] tasks = different files, no dependencies
- [Story] label maps task to specific user story for traceability
- Backend owns the contract: the DTOs and endpoints of a story land before its frontend calls
- Work on a `feature/student_questions` branch
- Avoid: `CourseContentAccess` or `TeacherOrAdmin` for questions, message text in logs or notifications, business logic in
  endpoints, throwing for expected failures, reading the clock directly
