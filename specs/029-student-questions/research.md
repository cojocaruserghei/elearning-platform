# Research: Student Questions to the Course Teacher (029)

Decisions for [plan.md](plan.md). Everything reuses what the app already has: no new package, service or port. No
Technical Context item is left open.

## R1. A question and its messages are two tables

- **Decision**: `CourseQuestion` (the conversation: course, student, state, source, counters) and
  `CourseQuestionMessage` (one text by the student or the teacher). The question doesn't expose a message collection:
  its methods (`Ask`, `AddFollowUp`, `AddReply`) check the rules, change the state and return the new message, which the
  handler adds through the repository.
- **Rationale**: Clarifications 2026-12-13 chose a full conversation. Loading every message to add one would grow
  without limit. The counters the rules need (`StudentMessagesInRow`, `HasReply`) are kept on the question.
  `LiveClassroom` and `ClassroomMessage` are separate in the same way.
- **Alternatives considered**: a `private List<T>` on the question (Principle II's pattern for child collections; it
  needs the whole conversation in memory for every write); one table with a parent ID (the state and source would be
  empty on most rows).

## R2. Where the code lives

- **Decision**: backend in `Application/Courses/Questions/` next to `Faq/` and `Materials/`; endpoints in
  `Api/Endpoints/Questions/` with `DTO/`; frontend in `src/features/questions/`.
- **Rationale**: questions belong to a course, and 012 set this layout for course content.
- **Alternatives considered**: a top-level `Application/Questions` feature (would split course content over two
  layouts).

## R3. Access has its own service, without Admins

- **Decision**: `CourseQuestionAccess` in `Courses/Questions/Services/` answers one question: is the caller this
  course's teacher, one of its enrolled students, or neither?
  - **Teacher**: has the Teacher role and `course.TeacherId` is their ID.
  - **Student**: otherwise, has the Student role and an Active enrollment in the course.
  - **Neither**: everyone else, so every operation answers 404 (FR-020), except asking in a Published course, which
    answers `NotEnrolled`.
  - The Admin role is never looked at (FR-016, BR-006).
- **Rationale**: `CourseContentAccess` (012) lets Admins in as staff, so reusing it would break the main privacy rule.
  Someone who owns the course is always on the teacher's side, even if they also have an enrollment in it (possible
  after 027 moves a course to a teacher who had joined it as a student).
- **Policy**: every endpoint uses `AuthenticatedUser`. `TeacherOrAdmin` would answer 403 to students before the handler
  runs, and it names Admins, who have no access here.
- **Alternatives considered**: a flag on `CourseContentAccess` (one wrong default away from showing questions to Admins).

## R4. Writes lock the question row

- **Decision**: follow-up, reply, correct, resolve and delete run in `IUnitOfWork.ExecuteInTransactionAsync` (012) and
  read the question with `SELECT ... FOR UPDATE` (`ICourseQuestionRepository.GetForUpdateAsync`).
- **Rationale**: the writes of one conversation then happen one after another, so:
  - two messages sent at once are both kept, and the last one decides the state (spec edge case);
  - a reply that arrives after a delete finds no question and gets 404; a delete that arrives after a reply finds
    `HasReply` and gets 409 (BR-002);
  - "the message you haven't seen" (R6) is compared with the real last message.
- **Alternatives considered**: a row version (`xmin`) with a retry, as on courses. A reply is an insert plus an update,
  so racing a delete can fail on the foreign key instead of the version and surface as a 500. Every handler would also
  need a retry loop.
- **Known limit**: an Admin moving the course in the same instant as the former teacher's reply is not serialized with
  it. The reply is either refused or saved just before the change. Every later request is refused. The same holds for
  archiving or unpublishing the course, and for the student leaving, in the same instant as a write.

## R5. Limits

- **Decision**:
  - 20 waiting questions (FR-007): `AskQuestion` runs in a transaction that first takes a PostgreSQL advisory lock for
    the course and student, then counts. This is the pattern of `ReserveQuotaAsync` (012).
  - 20 student messages in a row (FR-007): `StudentMessagesInRow` on the question, set back to 0 by a reply. The first
    message counts as 1. Marking resolved doesn't reset it.
  - A follow-up that opens a resolved question again isn't stopped by the limit of 20 waiting questions; the limit is
    only for new questions.
- **Rationale**: two new questions sent at once can't both take the last place.
- **Alternatives considered**: a count without a lock (can exceed the limit); HTTP rate limiting (a different rule).

## R6. Marking resolved sends the last message the person saw

- **Decision**: the resolve request carries `lastMessageId`. If the question's `LastMessageId` is different, the answer
  is 409 `NewMessage`; the client loads the conversation again and the person decides again (FR-013). Marking an already
  resolved question resolved succeeds and changes nothing, whatever `lastMessageId` is.
- **Rationale**: otherwise a teacher could close a follow-up they never saw.

## R7. The source is a snapshot plus an ID, without foreign keys

- **Decision**: `QuestionSource`, an owned value of the question: `Kind`, `ItemId`, `Title`, and for a chat message
  `ClassroomId`, `SenderName` and `Excerpt` (first 100 characters), and for a recording `TimeSeconds`. No foreign key.
  Whether the item still exists is looked up when questions are read, with one query per kind for the whole page.
- **Rationale**: FR-004 asks for the names as they were, and FR-005 for the question to outlive its source. One ID column
  for four tables can't have a foreign key.
- **Checks when asking** (`QuestionSourceResolver`), each with the student's own access:

| Kind | Must be true | Name kept |
|------|--------------|-----------|
| `Recording` | Same course, status Ready; time between 0 and `DurationSeconds` | Session title |
| `Document` | Same course, scan status Clean | `CourseMaterial.DisplayName` |
| `Faq` | Same course | The entry's question |
| `ChatMessage` | The message's classroom passes `IClassroomAccessService` and `IClassroomBlockStore`, and its session is in the same course | Session title, sender name, excerpt (the shared document's name when the message has no text) |

- **Still available**: a Ready recording, a Clean material, an existing FAQ entry. Chat messages are never deleted
  (004 FR-013), so they are always available. Opening an item goes through that item's own access check, so a question
  never widens access. `available` says only that the item exists: a student blocked from a chat later still sees the link,
  and the chat refuses them as it does today.
- **Alternatives considered**: four nullable foreign keys with `SET NULL` (more columns and joins for the same result).

## R8. Opening a source

| Kind | Opens | Change needed |
|------|-------|---------------|
| Recording | `/recordings/{id}?t={seconds}` | `RecordingPage` reads `t`; `RecordingPlayer` gets `startAt`. Its `load(url, position, resume)` already restores a position, so the first load passes `startAt` instead of 0. A value past the end is cut to the end |
| Document | Downloads it, like the Materials tab | None: `useDownloadMaterial` (012) |
| FAQ | `/courses/{id}?tab=faq&item={faqItemId}` | `FaqAccordion` and `FaqTab` open that entry and scroll to it |
| Chat message | `/classrooms/{classroomId}/chat?message={id}` | The chat page shows 50 messages a page, so the page number is needed: `GET /api/classrooms/{id}/messages` gains an optional `messageId` and returns the page that contains it. The page then scrolls to it and marks it |

- **Alternatives considered**: keeping the page number on the question (wrong as soon as a live class goes on); loading
  pages in the browser until the message appears (many requests for long chats).

## R9. Two notification types, emailed when the window closes

- **Decision**: `StudentQuestion = 14` (for the teacher) and `QuestionAnswered = 15` (for the student), raised by a new
  `IQuestionNotifier` through `INotificationPublisher` in the same save. Both combine within 5 minutes with the existing
  rule, and their emails go out when the window closes through two jobs shaped like `SendStudentEnrolledEmailJob` (025
  R5).
  - Teacher: combined per course, key `student-question:{courseId}`.
  - Student: combined per question, key `question-answered:{questionId}`.
- **Rationale**: FR-026 and FR-027 ask for the 025 rules. The type is an integer and the payload JSON, so no schema
  change. The payload has no message text (FR-019); it has the latest question's ID so the click can open that question
  inside the Questions tab.
- **Access is checked again before the email** (FR-029): unlike 025, the email concerns something only its current readers
  may know about. The jobs compare the recipient with `course.TeacherId`, or look for their Active enrollment. They don't
  use `CourseQuestionAccess`, because a job has no current user.
- **Known limit**: as for 025, two different students writing in the same instant can create two notifications instead
  of one combined.
- **Alternatives considered**: one type for both (the texts, icons and recipients differ); an email per message (against
  FR-026).

## R10. Reading: lists by page, conversations from the newest message back

- **Decision**:
  - Question lists use page numbers (20 per page, at most 50), like the other lists.
  - A conversation returns the 50 newest messages, oldest first, with `hasEarlier`. "Show earlier" asks for the messages
    before a given message ID.
  - The teacher's list has waiting questions of enrolled students first (by `WaitingSince`, oldest first), then all
    others by `LastMessageAt`, newest first.
  - The `Waiting` filter leaves out students who are no longer enrolled, so it matches the number on the tab. They are
    in the list without a filter, marked "No longer enrolled".
- **Rationale**: a reader wants the end of a conversation first. New messages don't shift the parts already loaded, as
  they would with page numbers.

## R11. Order of messages

- **Decision**: messages are ordered by `SentAt`, then `Id` (version 7 GUIDs). The question makes sure a new message is
  never earlier than its last one (`max(now, LastMessageAt)`).
- **Rationale**: API servers' clocks can differ slightly; the row lock (R4) gives the true order.

## R12. No duplicate on a double click

- **Decision**: the send buttons are disabled while a request runs, and a second submit is ignored until it ends.
- **Rationale**: the spec's edge case is the double click. The live chat and the FAQ form work the same way.
- **Alternatives considered**: a client-made message ID to make a repeated request harmless. It would also cover a lost
  response, which no other form in the app does; it can be added later without a schema change.

## R13. Message text never leaves the two tables

- **Decision**: handlers log IDs only. Notifications, emails, job arguments and addresses carry no text. Validation
  messages name the rule, never the value. EF Core's sensitive data logging stays off, as today.
- **Rationale**: FR-019 and SC-006. The quickstart searches the logs, Mailpit and the `Notifications` table for a marker
  text.

## R14. Live updates on the Questions tab

- **Decision**: when a `StudentQuestion` or `QuestionAnswered` notification arrives, the realtime provider (022)
  invalidates that course's question queries. The queries also refresh when the person returns to the browser tab
  (`refetchOnWindowFocus: true` on them, because `query-client.ts` turns it off by default).
- **Rationale**: clicking the notification while already on the tab must show the new message, and the notification
  already reaches the right person. No new hub or hub method.
- **Alternatives considered**: a SignalR group per question (more than the spec asks for).

## R15. Audio later

- **Decision**: nothing is added for audio now. A later feature would add a content kind (existing rows become text) and
  a storage key to `CourseQuestionMessages`.
- **Rationale**: access, state, source, limits and notifications work on messages, not on their text, so they stay as
  they are. An unused column now would be a guess.

## R16. Testing

- **Unit**: the entity (every state change, limits, deletion, order), the source resolver (each kind, each refusal), the
  access service (including an Admin, and an Admin who owns the course), every handler, validator and endpoint (success
  and each error), both payloads, the notifier and both email jobs, and the chat history's `messageId`.
- **Integration** (PostgreSQL, existing fixture): the repository's ordering, filter, waiting number and paging; the row
  lock with two writers; a reply racing a delete; the 20-question limit with two asks at once; the mapping of the owned
  source.
- **Frontend** (Vitest): the action rules, time parsing, the form with the source picker, the conversation view, both
  tabs with their roles, the notification texts and targets, and the start time of the player.
- **Privacy**: one table-driven test calls every operation as each kind of person in SC-003.
