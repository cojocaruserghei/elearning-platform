# Contract: Transcript Screens (030)

Colors, buttons, badges, dialogs, toasts and loading placeholders are the app's existing ones. All text is in en, ro and
ru.

## Routes

| Route | Who | Shows |
|-------|-----|-------|
| `/recordings/{id}` (existing) | Readers of the recording | The video with the panels Transcript and Chat |
| `/recordings/{id}/transcript` (new) | Teacher and Admin roles | The review page. Others get the app's usual redirect |

`?t={seconds}` keeps working. `?panel=transcript` or `?panel=chat` opens that panel.

## Recording page

1. When `hasTranscript` is true, the side column has two tabs, Transcript and Chat. Otherwise there is only Chat, as
   today, and the page asks for no transcript.
2. The teacher and Admins see, above the video, the state badge and a link: "Review transcript", "View transcript"
   (Admin), or the state's message. Students never see either.
3. **Transcript panel**:
   - A note: "Created automatically and reviewed by the teacher. It may contain mistakes."
   - Search (below), then the passages: time and text. The time is a button that plays the video from there.
   - The passage being spoken is marked, not only by color, and kept in view. Scrolling by hand stops that until "Back
     to the current passage" is chosen.
   - Text can be selected and copied. There is no download.
4. **Subtitles**: a switch "Subtitles" under the video, and the player's own button. Both always show the same state.
   Off at first; remembered on this device. Without a confirmed transcript there is neither. An unconfirmed transcript
   gives no subtitles on any page, also not to the teacher.
5. On small screens the video stays at the top while the panel scrolls, and one panel is shown at a time.

**Subtitle parts**: at most two lines of 37 characters, cut at spaces. A passage's time is divided among its parts by
their length. It ends at its own end or at the start of the next passage, whichever is first. Passages that start at the
same time follow each other within the time they share.

## Search

A text box with "3 of 12", Previous and Next. Letter case and diacritics don't matter. Every match is marked and the
current one differs. Enter goes to the next, Shift+Enter to the previous, Escape clears. Choosing a match scrolls to it
and doesn't move the video. "No matches" is announced to screen readers. The same box is on the review page, where it
searches the text as edited.

## Review page

The recording on one side, the passages on the other; on small screens the video stays at the top.

| State | What is shown |
|-------|---------------|
| Creating | "Creating transcript. We'll notify you when it's ready to review." With an earlier text: "Creating a new transcript. If it doesn't work, the earlier text is kept." |
| Waiting for review | Passages with editing; Save, Confirm, Create again. If `lastProblem` is set: "The new attempt didn't work. This is the earlier text." |
| Confirmed | Passages with editing; "Save changes for students", Withdraw; a line that enrolled students can read it |
| Failed | "Transcript failed" and "Try again", with the language choice |
| No speech found | "No speech found" and "Try again", with the language choice |

An Admin sees the passages without editing, and only Withdraw. In an Archived course the teacher sees the same, with
"This course is archived". The buttons follow `canEdit`, `canWithdraw` and `canCreateAgain`.

**Editing**

1. The languages found are listed at the top, for example "Romanian, English".
2. Each passage: its time as a button that plays from there, its text, Edit and Remove. Edit opens a text box with a
   counter (2,000). Removing marks the passage as removed, with Undo, until it is saved.
3. "Add passage": the time, filled with the video's current position and typed as `m:ss` or `h:mm:ss`; the text; and the
   language, filled with the neighbor's. It appears at its place, marked "Added", and stays editable. A time after the
   end is refused before sending.
4. Changed, added and removed passages are marked until saved, and their number stands by the Save button.
5. Space in a text box writes a space; a "Play or pause" button is always in reach.

**Confirm** opens a dialog: "All enrolled students will be able to read this transcript and turn on subtitles. Check the
passages where students speak, and remove what shouldn't be shared." The first time it adds "Students will be notified."
Unsaved changes are included. With no passage left, Confirm is off and a note says why.

**Create again** opens a dialog with the language choice (Recognize automatically, English, Romanian, Russian). When
there is a text: "The current text and your changes will be lost."

**Withdraw** opens a dialog: "Students will no longer see this transcript. Its text is kept."

**Leaving** with unsaved changes, by a link, Back or closing the tab, asks first (research R18).

## Failures

| Answer | What the person sees |
|--------|----------------------|
| 409 `ChangedSinceLoaded` | "This transcript was changed meanwhile." with "Load the latest" (loses their changes, and says so) and "Stay" |
| 404 while saving | The recording loads again. Still there: the course loads too, so a former teacher gets "You no longer own this course" (027). Gone: "This recording is no longer available" |
| 403 | "You can't do this." |
| 409 `NotEditable`, `AlreadyBeingCreated`, `Confirmed`, `NotWaitingForReview`, `NotConfirmed` | The page loads the new state. Unsaved text stays on the page and can be copied |
| 409 `NoPassagesLeft`, `CourseArchived`; 400 | Their own message; the text stays |
| Network or server error | The existing error message with Retry; the text stays |

A refresh in the background never replaces text that the teacher is editing.

## Recordings tab

| View | Change |
|------|--------|
| Course management (007) | Each recording shows the transcript's state with "Review transcript", "View transcript" or "Try again". The tab shows `transcriptsWaitingForReview`, hidden at 0. Recordings without a transcript look as today |
| Enrolled course (021) | "Transcript" on recordings with `hasTranscript` |
| Delete dialog (Admin) | Adds "Its transcript is deleted for good too." when there is one |

## Notices (FR-027, FR-039)

| Where | When | Text (en) |
|-------|------|-----------|
| Pre-join, above Enter | `transcriptPlanned` | "This class is recorded, and a written transcript is made. Enrolled students can read it after the teacher reviews it." |
| Top of the room, each time it opens | `transcriptPlanned` | The same, as a status message with a close button |
| Admin's watch page | `transcriptPlanned` | The same |
| REC badge explanation | `transcriptPlanned` | "This session is being recorded, and a written transcript will be made"; otherwise as today |
| Enroll step, with or without an invitation | Always | "Live sessions in this course are recorded, and a written transcript may be made. Your teacher reviews it and enrolled students can read it. By enrolling, you accept this." |

## Keyboard and screen readers

- Tabs work as in 021 FR-010. Every time, passage action, search step and dialog works with the keyboard alone.
- The passages are a list; each has `lang` set to its own language. The passage being spoken has `aria-current`, and its
  change isn't announced.
- After saving, confirming, withdrawing or an error, the result is announced and the focus stays where it was, or moves
  to the first wrong field.
