# Contract: Questions Screens (029)

Colors, buttons, badges, dialogs, toasts and loading placeholders are the app's existing ones. All text is in en, ro and
ru.

## Where the tab is

| Page | Tab | Shown to | Number on the tab |
|------|-----|----------|-------------------|
| Enrolled course view (021) | Questions, after FAQ | Students with an Active enrollment | Their questions (`totalCount`) |
| Course management view (007) | Questions, after FAQ | The course's teacher, also when they are an Admin too | Waiting questions (`waitingCount`); hidden at 0 |

An Admin who isn't the course's teacher has no tab, and the client sends no question request for them. `?tab=questions`
then opens the page's default tab.

`?tab=questions` shows the list. `?tab=questions&question={id}` shows that conversation, with a way back to the list.
Choosing another tab removes `question` from the address.

## Student: list

1. "Ask a question", when the course is Published. Otherwise a note says why asking is off: the course isn't published,
   or it is archived.
2. The questions, newest message first: the start of the text, the source if any, the state badge and the time of the
   last message. Each opens its conversation.
3. Empty: "You haven't asked anything in this course yet".

## Student: ask form

1. Text box with a character counter (2,000).
2. "What is it about? (optional)": a kind, then an item.
   - Recording: the Ready recordings, then an optional time typed as `m:ss` or `h:mm:ss`. Seconds and minutes after the
     first part go to 59. A time after the recording's length is refused before sending.
   - Document: the Clean materials. FAQ: the entries.
   - Chat message: the sessions that have a chat, then its messages page by page, choosing one.
   - A kind with no item is shown as not available. The chosen source can be removed.
   - The lists come from the hooks the other tabs already use.
3. The privacy note (FR-018): "Only you and this course's teacher can read this. If the course gets a new teacher, they
   can read it too. Other students and administrators can't."
4. Send is off while the text is empty or too long and while a request runs. On success the new conversation opens. On
   failure the text and the source stay and the message says why; `InvalidSource` points at the source.

## Teacher: list

1. A filter: All, Waiting, Answered, Resolved. All is the default.
2. The questions in the order the API gives: student name, start of the text, source, state badge, time of the last
   message, and "No longer enrolled" where it applies.
3. Empty: "No questions yet"; with a filter: "No questions are waiting", or the same for the other states.

## Conversation

1. The state badge and the source. The source is a link, or a download button for a document (research R8), or plain text
   with "No longer available". A recording with a time shows it, for example "Week 3, 12:40".
2. "Show earlier" when there are more messages, then the messages, oldest first: name, time, text with its line breaks,
   and "Edited" with the time. The two sides differ by name and position, not only by color. Text is shown as plain text;
   addresses in it are not made into links.
3. A box to write in, with a counter: 2,000 for the student, 4,000 for the teacher.
4. Actions:

| Action | Student | Teacher |
|--------|---------|---------|
| Write | Course Published | Course not Archived; student enrolled |
| Mark as resolved | Course not Archived; not resolved yet | Course not Archived; student enrolled; not resolved yet |
| Correct a reply | — | Own replies; as for writing |
| Delete | Course not Archived; no reply yet; after confirming | — |

When writing is off, a note says why: not published, archived, or the student is no longer enrolled.
`question-actions.ts` holds these rules; the API checks them again.

## Failures

| Answer | What the person sees |
|--------|----------------------|
| 404 while sending | "This question is no longer available"; the list loads again. The course and enrollment load again too, so a former teacher gets "You no longer own this course" (027) and a former student "You're no longer enrolled in this course" |
| 403 `NotEnrolled` | "You're no longer enrolled in this course"; the text stays in the box |
| 409 `NewMessage` | The conversation loads again with "There is a new message", and the person can mark it resolved again |
| 409 `TooManyWaiting`, `TooManyInRow`, `HasReply`, `StudentNotEnrolled`, `CourseNotPublished`, `CourseArchived` | Their own message; the text stays in the box |
| 404 when opening a question | The list, with "This question is no longer available" |
| Network or server error | The existing error message with Retry |

## Keyboard and screen readers

The tabs work as in 021 FR-010. The source picker, the filter and the dialogs work with the keyboard alone. After sending,
the box is emptied and keeps the focus, and the new message is announced. Errors are announced and linked to their field.

## Other screens

| Screen | Change |
|--------|--------|
| `/recordings/{id}` | `?t={seconds}` starts there, cut to the length; a missing or wrong value starts at 0 |
| Course page, FAQ tab (both views) | `&item={faqItemId}` opens that entry and scrolls to it |
| `/classrooms/{id}/chat` | `?message={id}` shows the page with that message, scrolls to it and marks it |
