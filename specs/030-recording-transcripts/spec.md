# Feature Specification: Recording Transcripts

**Feature Branch**: `030-recording-transcripts`

**Created**: 2026-12-14

**Status**: Draft

**Input**: User description: "After live record system should create a video transcribe, that will be offered to
teacher for review and edit. After teacher will review and confirm, it will become available for enrolled students."

**Depends on**:
- [013-session-recordings](../013-session-recordings/spec.md): session recordings, who can watch them, and deletion by
  an Admin. This feature replaces its assumption that transcripts are out of scope.
- [004-live-classrooms](../004-live-classrooms/spec.md) and
  [017-live-classroom-screen](../017-live-classroom-screen/spec.md): who can speak in a live class, and the REC badge.
- [002-enrollments](../002-enrollments/spec.md) and [008-course-invitations](../008-course-invitations/spec.md): Active
  enrollments, and the two ways a student joins a course.
- [001-course-management](../001-course-management/spec.md): who owns a course, and Archived courses being read-only.
- [007-course-management-ui](../007-course-management-ui/spec.md) and
  [021-student-course-view](../021-student-course-view/spec.md): the two course pages with a Recordings tab.
- [027-admin-assign-teacher](../027-admin-assign-teacher/spec.md): an Admin can move a course to another teacher.
- [011-notifications](../011-notifications/spec.md) and
  [022-realtime-notifications](../022-realtime-notifications/spec.md): in-app and email notifications, live delivery.
- [015-background-jobs](../015-background-jobs/spec.md): work that runs after the class and survives a restart.

## Clarifications

### Session 2026-12-14

- Q: May the sound of a class be sent to an outside company's service to create the transcript? → A: No. It is processed only on services that the platform's operator runs.
- Q: Can a teacher ask for transcripts of classes held before this feature was released? → A: No. Only classes that start after the release get a transcript.
- Q: What may Admins do with transcripts? → A: Read them in any state and withdraw a confirmed one. Only the course's teacher changes and confirms them.
- Q: How do students who enrolled before the release learn that their classes are now also transcribed? → A: A short notice, shown to everyone as they join a live class, says that it is recorded and transcribed. It needs no extra click.
- Q: When people switch between languages in one class, how is it written? → A: Each passage is written in the language it was spoken in: English, Romanian or Russian. The teacher can still choose one language for the whole transcript.
- Q: Do students also get subtitles on the video, besides the text panel? → A: Yes, made from the confirmed transcript, off by default, and each person can turn them on.
- Q: How soon after a class must its transcript be ready for review? → A: Within the length of the recording plus 15 minutes after the recording is Ready, when no other transcript is waiting.
- Q: At busy times, how many live classes may end at about the same time? → A: Up to 3.
- Q: Is the teacher reminded about a transcript that waits for review? → A: Yes, once, 3 days after it became ready, in the app and by email; waiting transcripts of one course are combined.
- Q: If the speech service is down for hours, do transcripts fail? → A: No. They wait and continue by themselves when it is back. Only real failures count toward the 3 attempts.

### Session 2026-12-15

- Q: Can the teacher add a passage where speech was missed? → A: Yes, at a time they choose in the recording. Splitting, joining and re-timing passages stay out.

## Current Behavior (context)

- Every live session is recorded automatically. When processing ends, the recording is Ready or Failed (013).
- When a recording is Ready, the course's teacher and the students with an Active enrollment are notified and can watch
  it, with the class chat shown in time with the video. Admins can watch it too.
- What was said in the class exists only as sound. Nobody can read it, search it or jump to a topic, and a student who
  can't hear the recording gets nothing from the speech.
- The recording has one sound track with all voices mixed together. It doesn't say who is speaking.
- Students who enroll are told that live sessions are recorded. Accepting an invitation uses the same enroll step, so they
  see it too.
- Only an Admin can delete a recording. Recordings are otherwise kept forever.

Terms used in this spec:

- **Transcript**: the written text of what was said in one recording.
- **Passage**: one part of a transcript, usually a sentence or a few, with the time in the recording where it starts.
- **Confirm**: the teacher approves the transcript, and enrolled students can read it from then on.
- **Withdraw**: hide a confirmed transcript from students again.
- **Subtitles**: the confirmed transcript's text shown on the video while it plays.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A transcript is created after the class (Priority: P1)

When the recording of a live session becomes Ready, the system writes a transcript of it without anyone asking. The
teacher is told when it is ready for review.

**Why this priority**: Everything else needs a transcript to exist. With only this story the teacher already has the
text of the class.

**Independent Test**: Hold a short live session in a Published course and say a few known sentences. Complete it and
wait until the recording is Ready. The teacher gets a notification, and the recording's transcript contains the
sentences, each near the time it was said.

**Acceptance Scenarios**:

1. **Given** a recording becomes Ready, **Then** creating its transcript starts without any action, and the teacher
   sees "Creating transcript" on that recording.
2. **Given** the transcript was created, **Then** it is "Waiting for review", and the course's teacher gets a
   notification that opens it.
3. **Given** the class was held in English, Romanian or Russian, **Then** the transcript is written in that language,
   and the teacher sees which language was recognized. **Given** people switched between these languages, **Then** each
   passage is written in the language it was spoken in.
4. **Given** a recording that Failed, **Then** no transcript is created for it.
5. **Given** a transcript is being created, **Then** the recording can be watched as today; nothing waits for the
   transcript.
6. **Given** anyone joins a live class that will get a transcript, **Then** they see a short notice that the class is
   recorded and that a written transcript is made, without having to click anything to enter.
7. **Given** a transcript has waited for its first confirmation for 3 days, **Then** the course's teacher gets one reminder
   that opens it. **Given** it still waits after that, **Then** no more reminders are sent.

---

### User Story 2 - The teacher reviews, corrects and confirms (Priority: P1)

The teacher opens the transcript next to the recording, listens to the parts that look wrong, corrects the text, removes
what shouldn't be shared, and confirms it.

**Why this priority**: The user asked that nothing reaches students before the teacher has reviewed it.

**Independent Test**: As the course's teacher, open a transcript that waits for review. Correct one passage, remove
another and save. Leave the page, come back and find the changes. Confirm, and see the state "Confirmed".

**Acceptance Scenarios**:

1. **Given** a transcript waiting for review, **When** the teacher opens it, **Then** they see all its passages in order
   with their times, together with the recording.
2. **Given** a passage, **When** the teacher chooses its time, **Then** the recording plays from there.
3. **Given** the teacher corrects passages or removes some, **When** they save, **Then** the changes are kept, the
   transcript still waits for review, and students still see nothing.
4. **Given** unsaved changes, **When** the teacher tries to leave the page, **Then** they are warned.
5. **Given** the teacher chooses to confirm, **Then** a dialog says that all enrolled students will be able to read the
   transcript, and reminds the teacher to check passages where students speak. **When** they accept, **Then** the
   transcript is "Confirmed" and includes their latest changes.
6. **Given** a transcript with no passages left, **Then** it can't be confirmed, and the teacher is told why.
7. **Given** something said in the recording is missing from the text, **When** the teacher pauses there and adds a passage,
   **Then** it appears among the others in the order of time, and is saved and confirmed like them.
8. **Given** a teacher who doesn't own the course, or an Admin, **When** they try to change or confirm the transcript,
   **Then** they are refused.

---

### User Story 3 - Enrolled students read the confirmed transcript (Priority: P1)

A student opens a recording and reads what was said beside the video. They can jump to a passage and follow the text
while the video plays.

**Why this priority**: This is the purpose of the feature. Without it the teacher's review has no use.

**Independent Test**: As a student with an Active enrollment, open the recording before the teacher confirms: there is
no sign of a transcript. After the teacher confirms, reload: the transcript is shown. Choose a passage and the video
plays from it.

**Acceptance Scenarios**:

1. **Given** a confirmed transcript, **When** an enrolled student opens the recording, **Then** they can open the
   transcript on the same page, with the teacher's corrections and without the removed passages.
2. **Given** the transcript, **When** the student chooses a passage, **Then** the video plays from its time.
3. **Given** the video plays, **Then** the passage being spoken is marked, and stays in view unless the student scrolled
   away.
4. **Given** a transcript that is not confirmed, whatever its state, **When** an enrolled student opens the recording or
   the list of recordings, **Then** nothing tells them that a transcript exists or is being prepared.
5. **Given** the teacher confirms a transcript for the first time, **Then** students with an Active enrollment get a
   notification that opens the recording with its transcript.
6. **Given** a person who can't watch the recording, **Then** they can't read its transcript either, and are refused in
   the same way as for a recording that doesn't exist.
7. **Given** a confirmed transcript, **When** a person turns on subtitles, **Then** the video shows the words of the passage
   being spoken, also in full screen. **Given** they haven't turned them on, **Then** the video shows none.
8. **Given** a transcript that is not confirmed, **Then** the video offers no subtitles to anyone.

---

### User Story 4 - Changing a confirmed transcript (Priority: P2)

The teacher notices a mistake after confirming, or wants to hide the transcript. They correct it, or withdraw it from
students.

**Why this priority**: Mistakes will be found after confirming, and something private may have been missed. The main flow
works without it.

**Independent Test**: As the teacher, correct a passage of a confirmed transcript: a student who reloads sees the new
text. Withdraw the transcript: the student no longer sees it. Confirm again: it is back.

**Acceptance Scenarios**:

1. **Given** a confirmed transcript, **When** the teacher changes it, **Then** the save action says that students will see
   the changes. After saving, students see the new text and nobody is notified.
2. **Given** a confirmed transcript, **When** the teacher withdraws it, **Then** students can't read it any more, and it
   is "Waiting for review" with its text kept.
3. **Given** a withdrawn transcript, **When** the teacher confirms it again, **Then** students can read it, and they are
   not notified a second time.
4. **Given** a confirmed transcript, **When** an Admin withdraws it, **Then** it is hidden from students in the same way.
   Only the teacher can confirm it again.

---

### User Story 5 - When the transcript can't be created or is wrong (Priority: P2)

If creating the transcript fails, finds no speech, or picks the wrong language, the teacher sees that and can have it
created again.

**Why this priority**: Failures will happen, and without a way out that class never gets a transcript. Most classes
won't need it.

**Independent Test**: Make the creation fail for one recording: the teacher sees "Transcript failed" and "Try again".
Let it work and try again: the transcript waits for review. Then create it again in another language.

**Acceptance Scenarios**:

1. **Given** creating a transcript fails, **Then** the system tries again by itself a few times. **When** it still fails,
   **Then** the teacher sees "Transcript failed" with a "Try again" action and gets one notification.
2. **Given** a recording with no recognizable speech, **Then** the teacher sees "No speech found" and can try again with a
   chosen language. They get no notification, and nothing is offered for review.
3. **Given** a transcript waiting for review where a language was recognized wrongly, **When** the teacher chooses one
   language for the whole transcript and creates it again, **Then** they are first warned that their changes
   to the current text will be lost.
4. **Given** any of these states, **Then** the recording can still be watched, and students see nothing about the
   transcript.
5. **Given** the speech service is down, **Then** new transcripts stay at "Creating transcript" and nobody is notified.
   **When** it is back, **Then** they are created without anyone asking.

---

### User Story 6 - Finding words in a transcript (Priority: P3)

A reader types a word and sees where it was said.

**Why this priority**: Helpful in long recordings, but the browser's own page search already covers part of it.

**Independent Test**: Open a confirmed transcript, search for a word said twice, and step through both places.

**Acceptance Scenarios**:

1. **Given** an open transcript, **When** the reader searches for text, **Then** every match is marked, the number of
   matches is shown, and they can step through them.
2. **Given** a Romanian transcript, **When** the reader searches without diacritics or in another letter case, **Then**
   the matches are found all the same.
3. **Given** no match, **Then** the reader is told so.

---

### Edge Cases

- **The recording is deleted by an Admin**: its transcript, with all its text, is deleted for good, whatever its state.
  The delete dialog says so. If the transcript was still being created, that stops and no result is kept.
- **The recording is deleted while the teacher edits the transcript**: saving is refused with "This recording is no longer
  available".
- **The course changes teacher (027) before the review**: the new teacher sees the transcript as it was last saved and can
  correct and confirm it. The former teacher loses access at once. If they were editing, their save is refused with
  "You no longer own this course".
- **The course changes teacher while the transcript is being created**: the teacher at the moment it is ready is notified.
- **The course's teacher is deactivated**: the transcript is created but nobody is notified. It waits until an Admin
  assigns another teacher.
- **The course is unpublished (Draft)**: review and confirmation work as usual. Enrolled students can read confirmed
  transcripts, as they can watch recordings.
- **The course is archived**: confirmed transcripts can still be read. Nobody can create, change or confirm one.
  Withdrawing still works, because it only hides text. A transcript that was being created is finished and waits. The
  teacher is notified as usual, and the page says that the course is archived. If the course is restored, the teacher can
  review it.
- **A student leaves the course or is removed**: they lose the transcripts together with the recordings. If they enroll
  again, they have both back. What they said in earlier classes stays in the transcripts.
- **The teacher edits the same transcript in two windows**: saving or confirming from the window with the older text is
  refused, and the teacher is asked to load the latest text. Nothing is overwritten silently.
- **The class was held in more than one language**: each passage is in its own language. When someone mixes languages
  within one sentence, the passage uses the main one of that sentence, and the teacher corrects it.
- **The class was held in a language that isn't supported**: the result will be poor or empty. The teacher leaves it
  unconfirmed.
- **Several people speak at once, or the sound is bad**: the text may be wrong or have gaps. The teacher can correct
  passages and add missing ones.
- **A class was already live when this feature was released**: it gets no transcript, because its participants were told only
  about recording.
- **A very short recording**: it gets a transcript if there is speech in it, otherwise "No speech found".
- **The longest recording (4 hours)**: it is transcribed like any other, and the page stays usable.
- **Many classes end at the same time**: transcripts wait in a queue, and the recording that was Ready first goes
  first. Live classes and recording never wait for them or get worse because of them.
- **The speech service is down for hours or days**: transcripts wait, however long it takes, and continue in queue order when
  it is back. The operator can see that it is down.
- **The server restarts while a transcript is being created**: the work is done again without anyone asking.
- **A student has the transcript open when it is withdrawn or corrected**: what is already on their screen stays until they
  reload or come back to the page.
- **A long passage is shown as subtitles**: it is shown in short parts one after another during its time, never as a block
  that covers the video.
- **The teacher never reviews**: they get one reminder after 3 days. The transcript stays hidden from students, and
  nothing is confirmed automatically.
- **The course is archived, or its teacher is deactivated, when a reminder is due**: no reminder is sent, also not later.
- **Someone's private information is found after confirming**: the teacher removes the passage, or an Admin withdraws the
  transcript. Removed text is not kept.

## Requirements *(mandatory)*

### Functional Requirements

**Creating**

- **FR-001**: When the recording of a session that started after this feature was released becomes Ready, the system MUST
  start creating its transcript without anyone asking. A recording that Failed MUST NOT get one. A
  recording has at most one transcript. In this spec, "released" means the moment the operator first turns automatic
  creation on. After that, a class gets a transcript if creation is on when it starts (Platform Work).
- **FR-002**: Creating a transcript MUST NOT delay, change or fail the recording, its "Recording available" notification,
  or any live class.
- **FR-003**: A transcript MUST be a list of passages in the order they were said. Each has its text and the time in the
  recording where it starts.
- **FR-004**: Spoken English, Romanian and Russian MUST be supported. The system MUST recognize by itself,
  among these three, the language of each passage, also when it changes during the class. It MUST write each passage in that
  language with its own letters and diacritics, and show the teacher which languages it used. It MUST NOT translate.
- **FR-005**: The transcript MUST NOT name or guess who is speaking. It covers what all participants say aloud in the
  recording. The class chat is not part of it.
- **FR-006**: If creating fails, the system MUST try again by itself, at most 3 attempts in total, also after a restart.
  Time when the speech service can't be reached MUST NOT count as an attempt (FR-043). After the last one the transcript
  MUST be "Failed". When there is no recognizable speech it MUST be "No speech found".
- **FR-043**: While the speech service can't be reached, transcripts MUST wait in the state Creating, without a time limit
  and without notifying the teacher, and MUST continue by themselves when it is back. The system MUST record for the
  operator that the service can't be reached, and when it is back.
- **FR-007**: The course's teacher MUST be able to start creating a transcript again when it is "Failed", "No speech
  found" or waiting for review. They MAY choose one language for the whole transcript; otherwise languages are
  recognized as in FR-004. Replacing a transcript that waits for review MUST be confirmed first, because its text and
  the teacher's changes are lost. If the new attempt doesn't give a text, the earlier one is kept.
- **FR-008**: The system MUST NOT create transcripts for sessions that started before this feature was released, and
  MUST NOT offer anyone an action to create one for them. Such a recording is shown as today, without a transcript state.

**Review and confirmation**

- **FR-009**: A new transcript MUST wait for review and MUST stay hidden from students until the course's current teacher
  confirms it. Nothing MUST ever confirm it automatically.
- **FR-010**: The teacher MUST be able to read the whole transcript together with the recording and to play the recording
  from any passage.
- **FR-011**: The teacher MUST be able to change the text of any passage and to remove passages. A passage has 1 to
  2,000 characters after trimming, as plain text. The times of existing passages can't be changed, and passages can't be
  split or joined.
- **FR-044**: The teacher MUST be able to add a passage at a time they choose, from the beginning to the recording's
  length, with the current position of the recording offered as the time. It follows the text rules of FR-011 and takes its
  place in the order of time, after any passage with the same time. Its language is that of the passage before it, or of
  the one after it if it is the first, and the teacher can choose another of the three. As subtitles, it is shown until the
  next passage starts, but at most 30 seconds. Adding is possible only in a transcript that waits for review or is
  confirmed.
- **FR-012**: The teacher MUST be able to save changes without confirming and to continue later. Text that couldn't be
  saved MUST stay on the page, and leaving with unsaved changes MUST give a warning.
- **FR-013**: Text replaced or removed by the teacher MUST NOT be kept after saving, and nobody can get it back.
- **FR-014**: Before confirming, the teacher MUST be told that all enrolled students will be able to read the text, and be
  reminded to check the passages where students speak. Confirming MUST include the changes on the page, and MUST be
  refused when no passage is left.
- **FR-015**: A save or confirmation based on text that has changed since the teacher loaded it MUST be refused, with
  the choice to load the latest.

**After confirmation**

- **FR-016**: The teacher MUST be able to change a confirmed transcript under the rules of FR-011 and FR-044. Saving
  MUST say that students will see the changes, and it makes them visible at once. At least one passage MUST remain.
- **FR-017**: The teacher and Admins MUST be able to withdraw a confirmed transcript. Students MUST NOT be able to read it
  from that moment on. It waits for review with its text kept, and the teacher can confirm it again.
- **FR-018**: A confirmed transcript MUST be withdrawn before it can be created again.

**Reading**

- **FR-019**: A confirmed transcript MUST be readable by exactly the people who may watch its recording at that moment
  (013 FR-005): students with an Active enrollment, the owning teacher and Admins.
- **FR-020**: Students MUST NOT see, or be able to find out, that an unconfirmed transcript exists, its state or its text.
- **FR-021**: The transcript MUST be shown on the recording's page with the video and the chat. Choosing a passage MUST play
  the video from its time, and the passage being spoken MUST be marked while the video plays.
- **FR-022**: A reader MUST be able to search the transcript's text, ignoring letter case and diacritics, and step
  through the matches.
- **FR-023**: There MUST be no action to download the transcript or the subtitles as a file. Readers can select and copy
  text in the transcript.
- **FR-040**: When a transcript is confirmed, everyone who may read it MUST be able to turn subtitles on and off on the
  video, also in full screen and with the keyboard alone. They are off until the person turns them on, and the choice is
  remembered on that device. A recording without a confirmed transcript MUST NOT offer subtitles, in line with FR-020.
- **FR-041**: Subtitles MUST show the same text and times as the confirmed transcript, at most two lines at a time. After a
  correction or a withdrawal, a person who loads the recording MUST get the new subtitles, or none.
- **FR-024**: The list of recordings MUST show the teacher and Admins the state of each transcript. It MUST show students
  only which recordings have a confirmed transcript. The teacher's Recordings tab MUST show how many wait for review.

**Privacy**

- **FR-025**: The sound of a class and its transcript MUST be processed only by services that the platform's operator
  runs. They MUST NOT be sent to an outside company's service, or be used to train or improve any speech system.
- **FR-026**: Any copy of the sound made to create the transcript MUST be deleted when that attempt ends, whether it worked
  or not.
- **FR-027**: Every notice that tells people about recording MUST also say that a written transcript is made, which the
  teacher reviews and enrolled students can read: the notice in the enroll step (002 FR-001a) and the explanation of the
  REC badge in the classroom. The enroll step is also where an invitation (008) is accepted. It speaks about all later
  classes, so it says that a transcript may be made. The REC badge mentions the transcript only in a class that will get
  one, and in short: the notice of FR-039 has already told the rest.
- **FR-039**: Everyone who joins a live class that will get a transcript MUST be shown, each time they join, a short notice
  that the class is recorded and that a written transcript is made. It MUST be visible before they can speak, MUST NOT need
  an extra click, and MUST be announced by screen readers. The system doesn't store who saw it.
- **FR-028**: The text of a transcript MUST NOT appear in notifications, emails, or the system's activity and error records.
- **FR-029**: When a recording is deleted, its transcript MUST be deleted for good with it, in any state. The delete dialog
  MUST say so.

**Access**

- **FR-030**: Only the course's current teacher MUST be able to create, change or confirm a transcript. When the course
  changes teacher (027), the new teacher MUST get these rights and the former MUST lose them at once.
- **FR-031**: Admins MUST be able to read a transcript in any state and to withdraw a confirmed one. They MUST NOT change,
  confirm or create one, unless they own the course as its teacher.
- **FR-032**: In an Archived course, creating, changing and confirming MUST be refused. Reading and withdrawing stay
  possible.
- **FR-033**: Confirming, withdrawing and deleting MUST be recorded in the system's activity records with who did it and
  when, without the text.

**Notifications**

- **FR-034**: When a transcript starts waiting for review because it was created, the course's current teacher MUST be
  notified. When the last attempt fails, the teacher MUST be notified once, also when an earlier text is kept (BR-004);
  the message then says so. "No speech found" MUST NOT notify anyone.
- **FR-035**: The first time a transcript is confirmed, every student with an Active enrollment MUST be notified, in the
  same save. Later confirmations and changes of the same transcript MUST NOT notify anyone, also when it was created again
  in between. Transcripts of the same course confirmed within 5 minutes MUST be combined into one notification with a
  count, with the rules of 011 FR-008.
- **FR-042**: When a transcript that was never confirmed has waited for review for 3 days since its text was created, the
  course's current teacher MUST be reminded, within 1 day. A transcript MUST NOT cause more than one reminder, also when it
  is created again. Reminders that are due for the same course on the same day MUST be combined into one with a count. No
  reminder MUST be sent in an Archived course or for a transcript that was withdrawn.
- **FR-036**: These notifications MUST follow the existing rules: the bell and Notifications page (011), live delivery
  (022), email copies under the existing preference in the recipient's language with an unsubscribe link (011 FR-005,
  FR-006, FR-010), and deletion after 180 days (011 FR-009). Deactivated users MUST NOT receive them.

**General**

- **FR-037**: All new text on screens, in notifications and in emails MUST be available in en, ro and ru, with correct
  plural forms. The transcript itself stays in the spoken languages.
- **FR-038**: Reading, searching, reviewing and confirming MUST work with the keyboard alone and with a screen reader, and
  each passage MUST be announced in its own language, not the app's.

### Key Entities *(include if feature involves data)*

- **Transcript** (NEW): belongs to one recording. Holds its state, the language the teacher chose for all of it, if any,
  its passages, when it was created, when and by whom it was last changed and confirmed, whether students were already
  notified, and whether the teacher was already reminded. States: Creating, Waiting for review, Confirmed, Failed, No
  speech found.
- **Passage** (NEW, part of a transcript): its position, the time where it starts and ends in the recording,
  its language, and its text.
- **Notification** (existing, 011): four new types: "transcript ready for review" and "transcript failed" (for the
  teacher; course, session), "transcripts waiting for review" (the reminder, for the teacher; course, number of
  transcripts), and "transcript available" (for students; course, session, number of transcripts).
- **Recording, session, course, enrollment** (existing): only read, except that deleting a recording deletes its transcript.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| Read a confirmed transcript | ✅ | own courses only | enrolled only | Same as watching the recording |
| Read an unconfirmed transcript, see its state | ✅ | own courses only | ❌ | course.TeacherId == current user |
| Try again, create again | ❌ | own courses only | ❌ | Course not Archived; a transcript exists (FR-007) |
| Change the text | ❌ | own courses only | ❌ | Course not Archived |
| Confirm | ❌ | own courses only | ❌ | Course not Archived |
| Withdraw | ✅ | own courses only | ❌ | In any course status |
| Delete (with the recording) | ✅ | ❌ | ❌ | As in 013 |
| Receive "ready for review", "failed" and the reminder | ❌ | ✅ | ❌ | The course's teacher at that time |
| Receive "available" | ❌ | ❌ | ✅ | Active enrollment |

**What this means for Admins**: Admins can already watch every recording, so reading the transcript shows them nothing
new. They can hide one after a complaint. They can't change or confirm one, because the user asked that the teacher does
the review. If a teacher can't do it, an Admin can move the course to another teacher. An Admin who also has the Teacher
role and owns the course acts as its teacher.

## Business Rules & State Transitions *(include if the feature changes entity status)*

| From | Event | To |
|------|-------|----|
| (none) | Recording becomes Ready (FR-001) | Creating |
| Creating | Text was created | Waiting for review |
| Creating | No recognizable speech | No speech found |
| Creating | The last attempt failed | Failed |
| Failed, No speech found | The teacher tries again | Creating |
| Waiting for review | The teacher creates it again and accepts the warning | Creating |
| Waiting for review | The teacher confirms | Confirmed |
| Confirmed | The teacher or an Admin withdraws | Waiting for review |
| Any | The recording is deleted | (removed) |

- **BR-001**: Any other transition is refused as a conflict, for example confirming a transcript that is being created.
- **BR-002**: Only Confirmed is visible to students. Every other state looks to them like no transcript.
- **BR-003**: Saving changes never changes the state.
- **BR-004**: When a transcript that had a text is created again and the new attempt ends as Failed or No speech found, it
  goes back to Waiting for review with the earlier text, and the teacher sees that the new attempt didn't work.
- **BR-005**: Access follows who owns the course now, not who taught the session.
- **BR-006**: If two actions meet, such as confirming and deleting the recording, the first one wins and the other is
  refused with a message.

## API Surface *(include if the feature exposes or changes HTTP behavior)*

| Operation | Who | Outcome on success | Failure outcomes |
|-----------|-----|--------------------|------------------|
| Read a transcript | Student (Active enrollment; only Confirmed), Teacher (owner), Admin | Passages with their languages; for the teacher and Admins also the state | Not found |
| List recordings of a course (existing, extended) | Readers of the course | Students: whether a confirmed transcript exists. Teacher and Admins: its state | Not found |
| Try again or create again | Teacher (owner) | Transcript is Creating | Not found (also without a transcript), Forbidden, Changed since loaded, Already being created, Confirmed, Course Archived |
| Save changes | Teacher (owner) | Text saved; visible at once if Confirmed | Not found, Forbidden, Invalid text, Time outside the recording, No passages left (if Confirmed), Changed since loaded, Being created, Course Archived |
| Confirm | Teacher (owner) | Transcript Confirmed; students notified the first time | Not found, Forbidden, No passages left, Changed since loaded, Not waiting for review, Course Archived |
| Withdraw | Teacher (owner), Admin | Transcript waits for review | Not found, Forbidden, Not confirmed, Changed since loaded |
| Delete a recording (existing, extended) | Admin | Recording and transcript removed | As in 013 |

People who can't watch the recording get "not found" for everything. A student asking for an unconfirmed transcript gets
the same "not found" as when there is none. "Forbidden" is only for people who may see the transcript but not do the action.

## Data & Migrations *(include if the feature stores new data)*

- **New or changed data**: transcripts with their passages, languages and state; four new notification types.
- **Existing data**: recordings of sessions that started before the release never get a transcript (FR-008).
- **Retention / deletion**: a transcript is kept as long as its recording, and is deleted with it. Unlike the recording's
  entry, which stays marked as deleted, no text of the transcript stays. Transcripts don't count toward the course's storage
  limit.

## Platform Work

- The operator runs the speech-to-text service alongside the other services (FR-025), locally and in production. Its needs in
  processor, memory and disk must be documented, as for recording.
- The operator can limit how many transcripts are created at once, and can turn automatic creation off. Whether a class
  gets a transcript is decided when the class starts, so that the notice of FR-039 is always right. A class that starts
  while it is off gets no transcript, also not later, and nothing else changes.

## Frontend Experience *(include if the feature has UI)*

- **Screens / routes affected**:
  - The recording's page: a Transcript panel next to Chat for everyone who may read it, and a subtitles switch on the video.
  - A review view for the teacher, opened from that page, the Recordings tab or the notification: the recording and the
    editable passages, with Add passage, Save, Confirm, Withdraw and Create again.
  - The Recordings tab on the course management page (007): the state of each transcript, the number waiting for review, and
    "Review transcript" or "Try again".
  - The Recordings tab on the student's course page (021): a "Transcript" mark on recordings that have a confirmed one.
  - Joining a live class (017): the notice of FR-039.
  - The enroll step (also used for invitations), the REC badge and the delete dialog: the texts of FR-027 and FR-029.
  - The bell, the Notifications page, the toast and the emails: the four new types. The reminder opens the transcript,
    or the Recordings tab when there are several.
- **Who sees it**: see Roles & Access. Admins see the review view without the editing controls, with Withdraw.
- **Empty / loading / error states**: teacher: "Creating transcript. We'll notify you when it's ready to review.",
  "Transcript failed" with "Try again", "No speech found" with a language choice. Students: without a confirmed transcript
  there is no Transcript panel. Loading placeholders and the existing error message with Retry.
- **Note for readers**: the panel says that the text was created automatically and reviewed by the teacher, and may have
  mistakes.
- **Small screens**: the video stays visible while reading, and Transcript and Chat are shown one at a time.
- **Localization**: en, ro and ru. Wording examples: "The transcript of Algebra basics in Algebra 101 is ready to
  review", "Transcript available in Algebra 101", "3 new transcripts in Algebra 101", "2 transcripts in Algebra 101 are
  waiting for your review", "Live sessions in this course are recorded, and a written transcript may be made. Your
  teacher reviews it and enrolled students can read it. By enrolling, you accept this."

## Realtime Behavior *(include if the feature touches live classrooms)*

- **Live updates**: the four notifications arrive live (022). An open page shows a new transcript or state when the person
  opens the notification, comes back to the browser tab or reloads.
- **Audio/video**: nothing changes in the live class except the notice on joining and the explanation of the REC badge.
  There are no live captions.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: When no other transcript is waiting, 95% of transcripts are ready for review within the length of the
  recording plus 15 minutes after the recording becomes Ready.
- **SC-014**: When up to 3 recordings become Ready at about the same time, all their transcripts are ready for review within
  the sum of their lengths plus 15 minutes for each. For three 1-hour classes that is 3 hours 45 minutes.
- **SC-002**: In test recordings with one clear speaker, at least 85% of the words are right in each of English, Romanian and
  Russian before any correction.
- **SC-013**: In test recordings where the speaker changes between two of these languages, and stays in each for at least 10
  seconds, at least 90% of passages are written in the language that was spoken.
- **SC-003**: 95% of the passages the system creates start within 2 seconds of the moment they are said.
- **SC-004**: A teacher can open a transcript from the notification, correct one passage and confirm it in under 2
  minutes, not counting the time to listen.
- **SC-005**: In access checks with an enrolled student, a withdrawn student, the owning teacher, a former teacher, another
  teacher, an Admin and a signed-out visitor, 0 people read a transcript or learn its state beyond the Roles & Access table.
- **SC-006**: 0 transcripts are readable by students without a confirmation by the course's teacher.
- **SC-007**: A withdrawn transcript or a removed passage can't be loaded by a student, as text or as subtitles, from 1
  second after the action.
- **SC-008**: After a recording is deleted, 0 characters of its transcript remain in the app's data.
- **SC-009**: 0 parts of any recording or transcript leave the operator's services while a transcript is created.
- **SC-015**: After the speech service was down for 24 hours, 100% of the transcripts that waited are created without anyone
  asking, and the first one starts within 10 minutes after the service is back.
- **SC-010**: Failing or slow transcripts cause 0 failed recordings and 0 live classes that can't start.
- **SC-011**: The transcript of a 4-hour recording opens within 3 seconds, and choosing a passage starts the video within 2
  seconds of its time.
- **SC-012**: All new text is shown in the user's language in en, ro and ru, with no untranslated text.

## Assumptions

Defaults chosen where the request left room. The user confirmed the first three:

- **Speech is processed on the operator's own services (FR-025, Clarifications 2026-12-14).**
  Students agreed that classes are recorded, not that their voices go to another company, and the rest of the platform's
  media handling is self-run too. An outside service might be more accurate and need less hardware, but it would need
  a legal basis, an agreement with the provider, and a new notice to students.
- **Only classes that start after the release get a transcript (FR-008, Clarifications 2026-12-14).** Students in earlier
  classes were told only that the class is recorded.
- **Admins can read and withdraw but not confirm (FR-031, Clarifications 2026-12-14).** Elsewhere Admins can usually
  do what a course's teacher can. Here the user gave the review to the teacher.
- **"Video transcribe" means a written transcript with times**, read beside the video and shown as subtitles on it
  (Clarifications 2026-12-14).
- **Students see nothing before the confirmation**, not even that a transcript is being prepared, so nobody expects one that
  the teacher may never confirm.
- **Corrections to a confirmed transcript are visible at once.** The teacher's save is their approval, so there is no second
  review step and no history of versions.
- **No speaker names.** The recording mixes all voices, and leaving names out also protects students. A teacher may type
  a name into a passage.
- **A student can ask the teacher to remove what they said.** This happens outside the app or through 029. There is no
  request button.
- **Supported spoken languages are the app's three languages.** More can be added later without changing the flow.
- **At most 3 classes end at about the same time** (Clarifications 2026-12-14). With more, the queue takes longer, and
  nothing else changes. The operator can add hardware to raise this.
- **The limits** of 3 attempts and 2,000 characters per passage are chosen defaults.
- **Existing copies of the data, such as database backups**, follow the operator's own rules and are outside SC-008.
- **Out of scope**: live captions, translated subtitles, translation, summaries, names of speakers, downloads,
  splitting, joining or re-timing passages, uploading or writing a transcript by hand, searching across recordings,
  using a transcript as the source of a question (029), and transcript numbers on the
  Admin dashboard (028).
