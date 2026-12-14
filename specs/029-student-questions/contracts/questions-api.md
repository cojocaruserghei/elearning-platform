# Contract: Course Questions API (029)

Backend owns these shapes (AGENTS.md). All routes start with `/api/courses/{courseId:guid}/questions` and use the policy
`AuthenticatedUser`; the handler decides who is the teacher and who is a student (research R3). Without a valid token
every route answers 401.

Errors are `ProblemDetails` with a stable code in `extensions.error`, as for materials and FAQ (012).

**404 `NotFound`** is the answer on every route for: a missing course or question, a question of another course or
another student, another teacher, a former teacher, a student without an Active enrollment, and an Admin who isn't the
course's teacher. The body is the same in every case. The tables below don't repeat it. The one exception is asking in a
Published course, which answers 403 `NotEnrolled` (section 1).

## Shapes

### Question

```json
{
  "id": "0193...",
  "status": "Waiting",
  "text": "Why does the sign change in step 3?",
  "createdAt": "2026-12-13T10:00:00Z",
  "lastMessageAt": "2026-12-13T10:00:00Z",
  "lastMessageId": "0193...",
  "messageCount": 1,
  "hasReply": false,
  "source": {
    "kind": "Recording",
    "itemId": "0192...",
    "title": "Week 3",
    "timeSeconds": 760,
    "classroomId": null,
    "senderName": null,
    "excerpt": null,
    "available": true
  },
  "student": { "id": "8b0c...", "displayName": "Ana Popescu", "isEnrolled": true }
}
```

| Field | Notes |
|-------|-------|
| `status` | `Waiting`, `Answered` or `Resolved` |
| `text` | The first message |
| `source` | null without a source. `kind`: `Recording`, `Document`, `Faq` or `ChatMessage`. `available` is false once the item is gone |
| `student` | null for the student; set for the teacher. `displayName` is null when there is none: the client shows "A student" |

### Message

```json
{
  "id": "0193...",
  "isReply": true,
  "isMine": false,
  "authorName": "Ion Rusu",
  "text": "Because both sides are multiplied by -1.",
  "sentAt": "2026-12-13T10:20:00Z",
  "editedAt": null
}
```

`authorName` is null when there is none: the client shows "A student" or "Teacher". `isMine` says whether the caller
wrote it, so the client can offer to correct it.

## 1. Ask a question

`POST /` (student)

```json
{
  "text": "Why does the sign change in step 3?",
  "source": { "kind": "Recording", "itemId": "0192...", "timeSeconds": 760 }
}
```

`source` is optional. `itemId` is the recording, material, FAQ entry or chat message ID. `timeSeconds` is optional and
allowed only for a recording.

Response **201** with the Question and `Location: /api/courses/{courseId}/questions/{id}/messages`.

| Status | `error` | When |
|--------|---------|------|
| 400 | (validation) | Text empty or over 2,000 characters; unknown kind; empty `itemId`; negative time, or a time with another kind |
| 400 | `InvalidSource` | The item is missing, in another course, or can't be opened by the student |
| 400 | `InvalidSourceTime` | The time is after the end of the recording |
| 403 | `NotEnrolled` | Published course, caller has no Active enrollment |
| 409 | `CourseNotPublished` | Enrolled, but the course is Draft or Archived |
| 409 | `TooManyWaiting` | 20 of the student's questions in this course are waiting |

In a Published course everyone without an Active enrollment gets `NotEnrolled`, also its own teacher and an Admin. It says
nothing about any question. In a Draft or Archived course they get 404.

## 2. List questions

`GET /?status=&pageNumber=1&pageSize=20`

`status` is optional (`Waiting`, `Answered`, `Resolved`). `pageSize` is 1 to 50.

Response **200**:

```json
{ "items": [], "totalCount": 0, "pageNumber": 1, "pageSize": 20, "totalPages": 0, "waitingCount": 0 }
```

- **Student**: only their own questions, newest message first. `waitingCount` is null.
- **Teacher**: every question of the course. Waiting questions of enrolled students first, the longest waiting first;
  then the others, newest message first. `waitingCount` counts waiting questions of enrolled students, whatever the
  filter. `status=Waiting` leaves out students who are no longer enrolled.

| Status | When |
|--------|------|
| 400 | Unknown status; page number or size out of range |

## 3. Read a conversation

`GET /{questionId}/messages?before={messageId}`

Response **200**: the 50 newest messages, or the 50 before `before`, always oldest first.

```json
{ "question": { }, "messages": [ ], "hasEarlier": false }
```

| Status | `error` | When |
|--------|---------|------|
| 400 | `InvalidBefore` | `before` isn't a message of this question |

## 4. Follow up

`POST /{questionId}/follow-ups` (the student who asked), body `{ "text": "..." }`

Response **201** with `{ "question": { }, "message": { } }`. The question is Waiting.

| Status | `error` | When |
|--------|---------|------|
| 400 | (validation) | Text empty or over 2,000 characters |
| 409 | `CourseNotPublished` | The course is Draft or Archived |
| 409 | `TooManyInRow` | 20 student messages without a reply in between |

The course's teacher gets 404 here.

## 5. Reply

`POST /{questionId}/replies` (the course's teacher), body `{ "text": "..." }`

Response **201** with `{ "question": { }, "message": { } }`. The question is Answered.

| Status | `error` | When |
|--------|---------|------|
| 400 | (validation) | Text empty or over 4,000 characters |
| 409 | `CourseArchived` | The course is Archived |
| 409 | `StudentNotEnrolled` | The student has no Active enrollment |

A student gets 404 here.

## 6. Correct a reply

`PUT /{questionId}/replies/{messageId}` (the teacher who wrote it), body `{ "text": "..." }`

Response **200** with the Message. The question's status doesn't change and nobody is notified.

| Status | `error` | When |
|--------|---------|------|
| 400 | (validation) | Text empty or over 4,000 characters |
| 403 | `NotYourReply` | The caller owns the course, but another teacher wrote the reply |
| 409 | `CourseArchived`, `StudentNotEnrolled` | As for a reply |

A `messageId` that isn't a reply of this question gets 404.

## 7. Mark resolved

`POST /{questionId}/resolve` (the student who asked, or the teacher), body `{ "lastMessageId": "0193..." }`: the newest
message the person has on screen.

Response **200** with the Question. An already resolved question stays as it is and also answers 200,
whatever `lastMessageId` is.

| Status | `error` | When |
|--------|---------|------|
| 409 | `NewMessage` | The question isn't resolved and there is a newer message; load the conversation again |
| 409 | `CourseArchived`, `StudentNotEnrolled` | As for a reply (`StudentNotEnrolled` only for the teacher) |

## 8. Delete a question

`DELETE /{questionId}` (the student who asked)

Response **204**. The question and its messages are gone.

| Status | `error` | When |
|--------|---------|------|
| 409 | `HasReply` | The question has a reply |
| 409 | `CourseArchived` | The course is Archived |

The course's teacher gets 404 here.

## 9. Chat history at a message (EXISTING, extended)

`GET /api/classrooms/{id}/messages` (004 FR-015, 017) gains an optional `messageId`. When that message is in the
classroom, the answer is the page that contains it and `pageNumber` says which one; the `pageNumber` in the request is
ignored. When it isn't, `messageId` is ignored. Access rules don't change.

## Frontend mapping

`src/features/questions/types.ts` and `api/questions-api.ts` mirror sections 1 to 8. `classroomApi.getClassroomMessages`
gains an optional `messageId`.
