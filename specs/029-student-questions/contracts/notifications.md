# Contract: Question Notifications (029)

Two new types in the existing list, count, read and live-delivery operations (011, 022). No new endpoint.

## Types

| `type` | Recipient | Opens |
|--------|-----------|-------|
| `StudentQuestion` | The course's teacher at the time of the message | `/courses/{courseId}?tab=questions&question={latestQuestionId}` |
| `QuestionAnswered` | The student who asked | `/courses/{courseId}?tab=questions&question={questionId}` |

Both open the Questions tab. If the question can't be opened any more (deleted, or the reader lost access), the tab
shows its list, or the course page its existing "not available" message.

`StudentQuestion` payload:

```json
{
  "courseId": "...",
  "courseTitle": "Algebra 101",
  "count": 3,
  "latestStudentName": "Ana Popescu",
  "latestIsFollowUp": false,
  "latestQuestionId": "..."
}
```

`QuestionAnswered` payload:

```json
{ "courseId": "...", "courseTitle": "Algebra 101", "questionId": "...", "count": 1 }
```

An empty `latestStudentName` means the student has no name; the client shows "A student". No payload, text or email
contains what anyone wrote (FR-019).

## When

| Event | Notification |
|-------|--------------|
| Question asked, follow-up sent | `StudentQuestion`, in the same save |
| Reply sent | `QuestionAnswered`, in the same save |
| Reply corrected, question resolved or deleted, any refused request | none |

**Combining** (025 FR-005): into the recipient's unread notification of the same type that is less than 5 minutes old,
per course for `StudentQuestion` and per question for `QuestionAnswered`. `count` adds up and the latest values win.
Deactivated recipients get nothing. Nobody is notified for being an Admin; an Admin who is the course's teacher is
notified as the teacher.

## Text (en; ro and ru translated, with plural forms)

| Case | In-app and toast |
|------|------------------|
| `StudentQuestion`, 1, question | "Ana Popescu asked a question in Algebra 101" |
| `StudentQuestion`, 1, follow-up | "Ana Popescu wrote back in Algebra 101" |
| `StudentQuestion`, several | "3 new messages from students in Algebra 101" |
| `QuestionAnswered`, 1 | "Your question in Algebra 101 was answered" |
| `QuestionAnswered`, several | "3 new replies to your question in Algebra 101" |

## Email

Sent once when the 5-minute window closes, if the recipient is active and their email notifications are on (011 FR-005),
in their preferred language, with the unsubscribe link (011 FR-006). The job checks access again first (FR-029) and sends
nothing when:

- `StudentQuestion`: the recipient no longer owns the course, or the latest question was deleted and no question of an
  enrolled student is waiting in the course;
- `QuestionAnswered`: the recipient no longer has an Active enrollment in the course.

Templates `StudentQuestion` and `QuestionAnswered`,
each in en, ro and ru, as subject, text and HTML. The subject is the in-app text. The body adds only a link to the
question.

## Frontend mapping

`src/features/notifications/`: both names in `notificationTypes` with their payload types (`types.ts`), texts
(`notification-text.ts`), targets (`notification-target.ts`) and icons (`notification-icons.ts`). When one of them
arrives, `NotificationsRealtimeProvider` invalidates that course's question queries (research R14).
