# Data Model: Student Questions to the Course Teacher (029)

Migration `AddCourseQuestions` adds two tables. No existing table changes.

## CourseQuestion (new, Domain)

The conversation between one student and the course's teacher. Table `CourseQuestions`.

| Property | Type | Rule |
|----------|------|------|
| `Id` | GUID | Version 7, set by the app |
| `CourseId` | GUID | FK to `Courses`, delete restricted |
| `StudentId` | GUID | FK to the users table, delete restricted |
| `Status` | `QuestionStatus` (int) | See the state table |
| `Source` | `QuestionSource?` | Set when asked, never changed |
| `CreatedAt` | timestamptz | When it was asked |
| `LastMessageAt` | timestamptz | Time of the newest message |
| `LastMessageId` | GUID | The newest message (research R6); no FK |
| `WaitingSince` | timestamptz, null | Set while Waiting: when the student started waiting |
| `MessageCount` | int, ≥ 1 | All messages |
| `StudentMessagesInRow` | int, 0–20 | Student messages since the last reply |
| `HasReply` | bool | True after the first reply; then it can't be deleted |

**Constants**: `MaxStudentMessageLength = 2000`, `MaxReplyLength = 4000`, `MaxStudentMessagesInRow = 20`,
`MaxWaitingPerStudent = 20` (per course).

**Indexes**: (`CourseId`, `StudentId`, `LastMessageAt`) for the student's list and the limit;
(`CourseId`, `Status`, `WaitingSince`) for the teacher's list and the waiting number.

**Check constraints**: `Status` in 1–3; `WaitingSince` is set exactly when `Status` is Waiting.

**Methods** (each takes the time; none reads the clock):

| Method | Does | Throws `InvalidOperationException` when |
|--------|------|------------------------------------------|
| `Ask(courseId, studentId, text, source, at)` (static) | Creates the question and its first message | — (`ArgumentException` for bad input) |
| `AddFollowUp(text, at)` | Returns the new message; Waiting | 20 student messages in a row |
| `AddReply(teacherId, text, at)` | Returns the new message; Answered; counter to 0 | — |
| `Resolve()` | Resolved; `WaitingSince` cleared; nothing when already Resolved | — |
| `EnsureCanBeDeleted()` | — | It has a reply |

The handlers check these rules first and return an error; the exceptions are the backstop (001 BR-004). Course status,
ownership and enrollment are checked in the handlers.

## QuestionStatus (new enum, Domain)

`Waiting = 1`, `Answered = 2`, `Resolved = 3`. Stored as int.

| From | Student writes | Teacher writes | Either resolves |
|------|----------------|----------------|-----------------|
| (new) | Waiting, `WaitingSince` = now | — | — |
| Waiting | Waiting, `WaitingSince` kept | Answered, `WaitingSince` = null | Resolved, `WaitingSince` = null |
| Answered | Waiting, `WaitingSince` = now | Answered | Resolved |
| Resolved | Waiting, `WaitingSince` = now | Answered | no change |

## CourseQuestionMessage (new, Domain)

Table `CourseQuestionMessages`. Created only by `CourseQuestion`.

| Property | Type | Rule |
|----------|------|------|
| `Id` | GUID | Version 7, set by the app |
| `QuestionId` | GUID | FK to `CourseQuestions`, delete cascades (FR-025) |
| `AuthorId` | GUID | The student, or the teacher at that time; FK to the users table, delete restricted |
| `IsReply` | bool | True when the teacher wrote it |
| `Text` | varchar(4000) | Trimmed, not empty; at most 2,000 characters when `IsReply` is false |
| `SentAt` | timestamptz | Never earlier than the previous message (research R11) |
| `EditedAt` | timestamptz, null | Last correction; replies only |

**Index**: (`QuestionId`, `SentAt`, `Id`).

**Method**: `Correct(text, at)`: replaces the text and sets `EditedAt`; throws when the message isn't a reply. It
doesn't change the question. A correction to the same text changes nothing.

## QuestionSource (new owned value, Domain)

Columns of `CourseQuestions`, all null when the question has no source.

| Property | Type | Used by |
|----------|------|---------|
| `Kind` | `QuestionSourceKind` (int): `Recording = 1`, `Document = 2`, `Faq = 3`, `ChatMessage = 4` | all |
| `ItemId` | GUID, no FK (research R7) | all |
| `Title` | varchar(300) | all: session title, document name, FAQ question, or session title |
| `TimeSeconds` | int, null, ≥ 0 | Recording only |
| `ClassroomId` | GUID, null | Chat message only, to open the chat |
| `SenderName` | varchar(256), null | Chat message only |
| `Excerpt` | varchar(100), null | Chat message only |

Made by one factory per kind (`ForRecording`, `ForDocument`, `ForFaq`, `ForChatMessage`), which cut long names and never
split a character pair such as an emoji. 300 characters hold the longest name today (an FAQ question).

`available` (whether it can still be opened) is not stored; see research R7.

## Who can do what

`CourseQuestionAccess` (research R3) decides teacher, student or neither. "Neither" always gets `NotFound`. After that:

| Operation | Checks, in order |
|-----------|------------------|
| Ask | Course Published, else `CourseNotPublished`; source valid, else `InvalidSource` or `InvalidSourceTime`; under 20 waiting, else `TooManyWaiting` |
| Follow up | Own question; course Published, else `CourseNotPublished`; under 20 in a row, else `TooManyInRow` |
| Reply | Question of the course; not Archived, else `CourseArchived`; student Active, else `StudentNotEnrolled` |
| Correct | As Reply, and the message is a reply of this question written by the caller, else `NotYourReply` (missing: `NotFound`) |
| Resolve | Own question or teacher; not Archived; student Active; already Resolved succeeds, whatever `lastMessageId` is; `lastMessageId` is the newest, else `NewMessage` |
| Delete | Own question; not Archived; no reply, else `HasReply` |

One exception to "neither gets `NotFound`" when asking: in a Published course, which anyone signed in can see, the error
is `NotEnrolled`. It says nothing about any question.

## Notifications (existing table, new types)

| Value | `NotificationType` | Recipient | Combine key |
|-------|--------------------|-----------|-------------|
| 14 | `StudentQuestion` | The course's teacher | `student-question:{courseId}` |
| 15 | `QuestionAnswered` | The student who asked | `question-answered:{questionId}` |

**StudentQuestionPayload**: `courseId`, `courseTitle`, `count` (≥ 1), `latestStudentName` (may be empty; never an email
address or user name), `latestIsFollowUp`, `latestQuestionId`.

**QuestionAnsweredPayload**: `courseId`, `courseTitle`, `questionId`, `count` (≥ 1).

Combining adds the counts; the other fields take the new values.

**Jobs**: `SendStudentQuestionEmailJob` and `SendQuestionAnsweredEmailJob` (`NotificationId`, `UserId`), run when the
5-minute window closes, up to 3 attempts. Each checks access again first and sends nothing when the recipient lost it
(contracts/notifications.md "Email").

**Emails**: `StudentQuestionEmail` (`RecipientName`, `CourseId`, `CourseTitle`, `Count`, `LatestStudentName`,
`LatestIsFollowUp`, `LatestQuestionId`) and `QuestionAnsweredEmail` (`RecipientName`, `CourseId`, `CourseTitle`,
`QuestionId`, `Count`).

## Read models (Application)

- **QuestionListItem**: the question's fields, the first message's text, the student's name and whether they are
  enrolled (teacher only), and the source with `available`.
- **QuestionConversation**: the `QuestionListItem`, up to 50 messages with author names, and `hasEarlier`.

## Deleting

- A student's delete removes the question and, by cascade, its messages.
- Leaving the course, or deleting a source, changes nothing here.
- A course with questions always has an enrollment, so 001 FR-014a already stops it from being deleted; the restricted
  foreign key is the backstop.
