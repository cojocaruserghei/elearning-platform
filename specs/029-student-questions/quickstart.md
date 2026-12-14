# Quickstart: Student Questions to the Course Teacher (029)

How to check the feature end to end. Contracts: [questions-api.md](contracts/questions-api.md),
[questions-ui.md](contracts/questions-ui.md), [notifications.md](contracts/notifications.md).

## Prerequisites

- Local services running (`docker compose up -d`), including Mailpit; the API and the web app running; the migration
  `AddCourseQuestions` applied.
- People: Teacher T with a Published course, Teacher T2, Admin A, and Students S1 and S2 enrolled in the course. Use separate
  browsers or profiles so the sessions stay apart.
- In the course: a Ready recording, a document, an FAQ entry, and a completed session with more than 50 chat messages.
- Email notifications on for T and S1 (Settings).

## Automated checks

From the repository root:

```powershell
dotnet format EducationPlatform.slnx --verify-no-changes
```

```powershell
dotnet build EducationPlatform.slnx
```

```powershell
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
```

```powershell
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
```

```powershell
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj
```

From `frontend/education-platform-web`: `npm run lint`, `npm run build`, `npm test`.

## Scenarios

### S1. Ask and answer (US1, SC-001, SC-002)

1. S1 opens the course, the Questions tab, and asks "MARKER-Q why does the sign change?". Expected: it is first in the list,
   "Waiting for an answer".
2. T opens the Questions tab. Expected: the number 1 on the tab and the question with S1's name.
3. T replies "MARKER-R because of the factor". Expected: "Answered" for both; S1 sees the reply with T's name and the time.
4. Try an empty text and one of 2,001 characters. Expected: refused, the text stays.

### S2. Privacy (US2, SC-003)

With the question of S1:

1. S2's Questions tab doesn't show it, and its count doesn't include it.
2. Admin A opens the course: no Questions tab; `?tab=questions` opens Details; the browser sends no question request.
3. With the tokens of S2, T2 and A, call every route of the contract with S1's question ID. Expected: 404 each time, with the
   same body as for a made-up ID. The only exception is asking, which has no question ID: 403 `NotEnrolled` for T2 and A,
   while S2 is enrolled and can ask. Without a token: 401.
4. A moves the course to T2 (027). Expected: T2 sees the whole conversation and can reply; T's open page says "You no longer own
   this course" on the next action, and T gets 404. Move the course back.
5. Give A the Teacher role and make A the course's teacher. Expected: A now has the tab. Undo it.

### S3. Sources (US3, SC-007, SC-008)

1. Ask four questions, one per kind of source. For the recording enter 1:30. For the chat choose a message after the 50th.
2. As T, open each source. Expected: the recording starts within 2 seconds of 1:30; the document downloads; the FAQ tab opens on
   the entry; the chat opens on the right page with the message marked.
3. Enter a time after the end of the recording. Expected: refused with a message about the time.
4. Send a document ID of another course through the API. Expected: 400 `InvalidSource`.
5. Delete the document, the FAQ entry and the recording (Admin). Expected: the questions still show the names, and the time,
   marked "No longer available".

### S4. Conversation (US4)

1. S1 follows up on the answered question. Expected: "Waiting" again and counted on T's tab.
2. Either marks it resolved. Expected: "Resolved" for both, not counted. A new message opens it again.
3. Keep T's conversation open, send a follow-up as S1 from another browser, then mark it resolved as T without loading again.
   Expected: the new message is shown and the question still waits.
4. Send 20 messages in a row as S1. Expected: the next one is refused until T replies.
5. Have 20 waiting questions. Expected: the next one is refused; a follow-up still works.

### S5. Notifications (US5, SC-004, SC-005, SC-009)

1. With T's app open, S1 asks a question. Expected within 5 seconds: toast, sound and "S1 asked a question in {course}". Don't
   open it yet: a read notification isn't combined.
2. S1 and S2 send three more messages within 5 minutes while T doesn't open the bell. Expected: one notification, "4 new messages
   from students in {course}", and after 5 minutes one email in Mailpit (`http://localhost:8025`). Then click the notification.
   Expected: the latest question opens on the Questions tab.
3. T replies. Expected: S1 is notified and S2 isn't; after 5 minutes S1 has one email in their language.
4. Turn T's email notifications off and ask again. Expected: in-app only.
5. Resolve, correct and delete. Expected: no notification.
6. With T's email on again, S1 asks a question and A moves the course to T2 within 5 minutes. Expected: no email to T. Move the
   course back.

### S6. Fixing mistakes (US6)

1. S1 deletes a question without a reply. Expected: gone for both.
2. Write a reply as T, delete the question as S1 before sending, then send. Expected: "This question is no longer available".
3. A question with a reply has no delete action; through the API: 409 `HasReply`.
4. T corrects a reply. Expected: S1 sees the new text and "Edited". After the course moves to T2, T2 can't correct T's reply
   (403 `NotYourReply`).

### S7. Course and enrollment changes

| Change | Expected |
|--------|----------|
| Unpublish the course | S1 reads but can't ask or write; T can reply; both can resolve |
| Archive it | Both only read |
| S1 leaves the course | S1 has no tab and gets 404; T sees "No longer enrolled", can't reply, and the number drops |
| S1 enrolls again | Everything is back |

### S8. No text outside the conversation (SC-006)

Search the API logs, the emails in Mailpit and the `PayloadJson` column of `Notifications` for `MARKER-Q` and `MARKER-R`.
Expected: no match.

### S9. Languages and keyboard (SC-010)

1. Repeat S1 and S5 in ro and ru. Expected: no untranslated text, correct plurals, and emails in the recipient's language.
2. Ask a question with a source, reply and resolve with the keyboard alone.
