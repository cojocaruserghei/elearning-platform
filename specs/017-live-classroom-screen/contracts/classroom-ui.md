# Contract: Classroom UI (017)

## Routes

| Route | Who | Page |
|-------|-----|------|
| `/classrooms/:classroomId` | Signed in; access checked by the join call | `ClassroomPage` |
| `/classrooms/:classroomId/chat` | Signed in; access checked by the history call | `SessionChatPage` (read-only) |

Admins opening `/classrooms/:id` get the regular screen only if they are the course's teacher;
otherwise they are sent to 016's `/live-classes/:id/watch`.

## Entry points

| Place | Teacher | Student (Active) |
|-------|---------|------------------|
| Sessions tab (owner view) | Join session on Live; View chat on Completed with chat | n/a |
| Course page (student view) | n/a | Join session on Live; View chat on Completed with chat |
| Schedule | Join on Live (via `classroomPath`) | Join on Live |
| Notification "is live" | n/a | Opens the classroom |

## Pre-join

Camera preview, microphone level meter, camera and microphone pickers, camera and microphone toggles,
"Enter classroom". Messages: access refused (how to allow it), device busy, no device. Students without
permission see the toggles disabled with "Ask the teacher to allow you".

## In the room

- **Header**: course and session titles, running time, REC badge, participant count, Leave, Finish
  session (teacher only, warning as in 016).
- **Stage**: screen share first, then teacher, then others; up to 9 tiles with paging; name label and
  muted indicator on each tile; "Turn on sound" when autoplay is blocked.
- **Control bar**: camera, microphone, screen share (disabled for students without permission), raise
  hand (students), chat and participants toggles on narrow screens.
- **Chat panel**: messages with sender and time; "New messages" marker when scrolled up; input with
  2,000-character counter; teacher's paperclip opens Share document (Upload file | Course materials).
- **Attachment card**: file name, type icon, size; "Checking…" (Pending), Open/Download (Clean),
  "Rejected" (no link), "File no longer available" (deleted).
- **Participants panel** (teacher): name, hand, publishing state; Allow/Stop, Lower hand, Remove (with
  confirmation).
- **States**: Connecting, Reconnecting…, Connection lost (Retry), This session has ended (Back to
  course), You were removed (Back to course), You joined from another tab.

## Share document dialog (teacher)

- Upload: file input limited to the 012 types; type and 25 MB checked before upload; progress; then
  shared automatically.
- Course materials: list of Clean materials with search; Share.
- Optional message text.

## Session chat page (read-only)

Course and session titles, date; messages and attachment cards, paged oldest first; no input.

## Translation keys (en, ro, ru)

`classroom.*` (prejoin, controls, states, header, participants, share, attachment, chat),
`sessions.join`, `sessions.viewChat`, `notifications.sessionStarted`.
