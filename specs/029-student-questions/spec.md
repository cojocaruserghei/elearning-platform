# Feature Specification: Student Questions to the Course Teacher

**Feature Branch**: `029-student-questions`

**Created**: 2026-12-13

**Status**: Draft

**Input**: User description: "Student should be able to write questions to teacher (only in enrolled course) and
optionally set the source of the question recording, document, FAQ or chat messages. Questions should be visible
only to teacher of the course and student who asked it. Teacher can answer to the question and student should be
able to view the answer to his question. Questions should be writen and answered as text, but with vision that in
future we will use audio recordings"

**Depends on**:
- [002-enrollments](../002-enrollments/spec.md): Active and Withdrawn enrollments, and removal by staff.
- [001-course-management](../001-course-management/spec.md): who owns a course, and Archived courses being
  read-only.
- [012-course-materials](../012-course-materials/spec.md): course documents (materials) and the course FAQ.
- [013-session-recordings](../013-session-recordings/spec.md): session recordings and who can watch them.
- [004-live-classrooms](../004-live-classrooms/spec.md) and
  [017-live-classroom-screen](../017-live-classroom-screen/spec.md): the live classroom chat, kept and readable
  after class ("View chat").
- [021-student-course-view](../021-student-course-view/spec.md) and
  [007-course-management-ui](../007-course-management-ui/spec.md): the two course pages that get a new tab.
- [027-admin-assign-teacher](../027-admin-assign-teacher/spec.md): an Admin can move a course to another teacher.
- [011-notifications](../011-notifications/spec.md),
  [022-realtime-notifications](../022-realtime-notifications/spec.md) and
  [025-enrollment-notifications](../025-enrollment-notifications/spec.md): in-app and email notifications, live
  delivery, and combining notifications.

## Clarifications

### Session 2026-12-13

- Q: After the teacher answers a question, can the student reply in the same place? → A: Yes, a full conversation; the student and the teacher can keep writing under the same question.
- Q: When a course moves to another teacher, what does the new teacher see of earlier question conversations? → A: All of them; the new teacher continues them and the former teacher loses access.
- Q: How does a question stop counting as waiting for the teacher? → A: A student message makes it waiting and a teacher reply makes it answered. The student or the teacher can also mark it resolved, and a new message from either opens it again.
- Q: Can a student who left the course, or was removed, still read their questions? → A: No, until they enroll again; the conversations are kept.
- Q: Can a question about a recording point to an exact moment in it? → A: Yes, an optional time; opening the source starts the recording there.

## Current Behavior (context)

- A student has no private way to ask the teacher something. The live classroom chat is seen by everyone in the
  class, and nobody can post in it after the session ends.
- All four sources the user named exist today, and actively enrolled students can already read each of them:

| Source | What it is today | What a student can read |
|--------|------------------|-------------------------|
| Recording | The recording of a session that was recorded (013) | Ready recordings |
| Document | A course material: a file with a name (012) | Materials that passed the virus check |
| FAQ | Up to 100 question-and-answer entries per course, written by staff (012) | Every entry |
| Chat message | Messages of a session's live classroom, kept for good (004, 017) | Messages of sessions whose chat they may open |

- The FAQ is written by staff for the whole class. It is not a place for students to ask, and this feature does
  not change it.

Terms used in this spec:

- **Question**: the whole conversation between one student and the course's teacher, started by the student's first
  message.
- **Follow-up**: any later message the student writes in that conversation.
- **Reply**: any message the teacher writes in it.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A student asks the teacher a question and reads the answer (Priority: P1)

A student in an enrolled course writes a question to the teacher. The teacher sees it in the course, writes a
reply, and the student reads that reply under their question.

**Why this priority**: This is the request. Asking without answering, or answering without the student seeing it,
has no value, so the full round trip is the smallest useful slice.

**Independent Test**: As a student with an Active enrollment, ask a question in a Published course. As the
course's teacher, open the course's Questions tab, find the question and reply. As the student, open the Questions
tab and read the reply.

**Acceptance Scenarios**:

1. **Given** a student with an Active enrollment in a Published course, **When** they open the course, **Then**
   they see a Questions tab with their own questions in this course and an "Ask a question" action.
2. **Given** the student writes a question, **When** they send it, **Then** it appears at the top of their list as
   "Waiting for an answer", with the time it was sent.
3. **Given** the course's teacher opens the Questions tab of the course, **Then** they see the question, the
   student's display name and the time, with waiting questions shown first.
4. **Given** a waiting question, **When** the teacher writes a reply and sends it, **Then** the question becomes
   "Answered" for both of them.
5. **Given** an answered question, **When** the student opens it, **Then** they see the reply, the name of the
   teacher who wrote it and when.
6. **Given** an empty message, or one over the length limit, **When** the person tries to send it, **Then** it is
   refused with a clear message and their text is kept.
7. **Given** a student who is not actively enrolled in the course, **Then** they have no Questions tab, and any
   attempt to ask is refused.

---

### User Story 2 - Questions stay private (Priority: P1)

A student can ask freely because only they and the course's teacher can read the conversation. Other
students, other teachers and Admins cannot.

**Why this priority**: The user stated this as a rule of the feature. It must hold from the first release, because
a question that was shown to the wrong person can't be made private again.

**Independent Test**: With one question asked by Student A in Teacher T's course, try to see it, or any sign of
it, as another student in the same course, as another teacher, and as an Admin. Only Student A and Teacher T can.

**Acceptance Scenarios**:

1. **Given** Student B enrolled in the same course, **When** they open the Questions tab, **Then** they see only
   their own questions, and nothing tells them that Student A asked one.
2. **Given** a teacher who doesn't own the course, **When** they try to open the course's questions, **Then** they
   are refused in the same way as for a course that doesn't exist.
3. **Given** an Admin on the course's management page, **Then** there is no Questions tab and no question count,
   and any attempt to read, reply to, resolve or delete a question is refused.
4. **Given** the student is writing a question, **Then** the form says who will be able to read it: the course's
   current teacher, and a new teacher if the course gets one.
5. **Given** an Admin moved the course to another teacher (027), **Then** the new teacher sees all of the course's
   questions, with every earlier message, and can continue them, and the former teacher can no longer see any of
   them.

---

### User Story 3 - A student points to what the question is about (Priority: P2)

When asking, the student can attach one source from the same course: a recording, a document, an FAQ entry or a
chat message. The teacher sees it with the question and can open it.

**Why this priority**: It saves the teacher from guessing what "I didn't understand this part" refers to, but a
question without a source is already useful.

**Independent Test**: In a course that has a recording, a document, an FAQ entry and a session with chat messages,
ask four questions, one with each kind of source. As the teacher, check that each question names its source and
opens it.

**Acceptance Scenarios**:

1. **Given** the question form, **Then** the source is marked as optional, and the question can be sent without
   one.
2. **Given** the student chooses to add a source, **When** they pick a kind, **Then** they can choose one item of
   that kind from this course, among the items they can open themselves.
3. **Given** the student picks "Chat message", **Then** they first pick a session that has a chat, and then one
   message in it.
4. **Given** the course has no item of a kind, **Then** that kind is shown as not available.
5. **Given** the student picks a recording, **Then** they can also enter a time in it, such as 12:40. The question
   shows that time, and opening the source starts the recording there. Without a time it starts at the beginning.
6. **Given** a question with a source, **When** the student or the teacher looks at it, **Then** they see the kind
   and name of the source, and can open the item where the app already shows it.
7. **Given** the source was deleted later, **Then** the question still shows the kind and the name it had when the
   question was asked, marked "No longer available", and nothing can be opened.
8. **Given** an item from another course, or one the student can't open, **When** it is sent as a source, **Then**
   the question is refused and the student can pick another source without losing their text.
9. **Given** a time that is after the end of the recording, **When** the student sends the question, **Then** it is
   refused with a message about the time.

---

### User Story 4 - The student and the teacher continue the conversation (Priority: P2)

After a reply, the student can write back under the same question, and the teacher can reply again, for as long as
they need. Either of them can mark the question resolved when nothing more is needed.

**Why this priority**: A first answer often leads to "and what about...". Without this the student must start over
and repeat the context, but one question with one reply already has value.

**Independent Test**: As the student, write a follow-up under an answered question: it goes back to waiting and the
teacher sees it among the waiting ones. Reply as the teacher, then mark it resolved as the student: it no longer
counts as waiting.

**Acceptance Scenarios**:

1. **Given** an answered question, **When** the student writes a follow-up, **Then** the question is waiting again
   and both see all its messages, oldest first, each with who wrote it and when.
2. **Given** any question they can write in, **When** the teacher sends another reply, **Then** it is added to the
   conversation and the question is "Answered".
3. **Given** a waiting question whose last message needs no reply ("Thank you!"), **When** the teacher or the student
   marks it resolved, **Then** it shows as "Resolved" for both and no longer counts as waiting.
4. **Given** a resolved question, **When** the student writes in it, **Then** it is waiting again; **When** the teacher
   writes in it, **Then** it is answered again.
5. **Given** the student sent a follow-up that the teacher's page doesn't show yet, **When** the teacher marks the
   question resolved, **Then** it stays waiting, and the teacher is shown the new message first.

---

### User Story 5 - Both sides learn about new messages (Priority: P2)

The teacher is notified when a student asks or follows up, and the student is notified when the teacher replies, so
nobody has to keep checking the course page.

**Why this priority**: Without it questions may wait unseen, but the feature still works for people who open the
course.

**Independent Test**: With both signed in, ask a question: the teacher gets a notification that opens the course's
Questions tab. Reply to it: the student gets one that opens their Questions tab. With email notifications on, each
also gets an email in their own language.

**Acceptance Scenarios**:

1. **Given** a student asks a question or writes a follow-up, **Then** the course's current teacher gets a notification
   naming the student and the course, live, with the toast and sound of 022.
2. **Given** the teacher replies, **Then** the student who asked gets a notification naming the course.
3. **Given** the recipient opens the notification, **Then** the course opens on its Questions tab.
4. **Given** the recipient's email notifications are on (011 FR-005), **Then** they also get an email in their
   preferred language with an unsubscribe link; when off, only the in-app notification is created.
5. **Given** several student messages in one course within 5 minutes, and the teacher hasn't read the first
   notification, **Then** the teacher gets one combined notification and at most one email for them, as for enrollments
   (025 FR-005). **Given** several replies to one question within 5 minutes, **Then** the same holds for the student.
6. **Given** any of these notifications or emails, **Then** it doesn't contain the text of any message.
7. **Given** a question is marked resolved, **Then** nobody is notified.

---

### User Story 6 - Fixing mistakes (Priority: P3)

A student can delete a question that has no reply yet, and a teacher can correct a reply they wrote.

**Why this priority**: Useful for typos and for questions the student solved alone, but not needed for the core
exchange.

**Independent Test**: As a student, delete a question without replies: it disappears for both sides. As the teacher,
correct a reply: the student sees the new text marked as edited.

**Acceptance Scenarios**:

1. **Given** a question without a reply, **When** the student who asked it deletes it and confirms, **Then** it is
   gone for the student and the teacher, with all its messages.
2. **Given** a question with at least one reply, **Then** the student can't delete it. They can mark it resolved.
3. **Given** a reply, **When** the teacher who wrote it changes it, **Then** the student sees the new text, marked
   "Edited" with the time. The question's state doesn't change and no notification is sent.
4. **Given** the student deletes a question while the teacher is writing a reply, **When** the teacher sends it,
   **Then** it is refused with "This question is no longer available", and the question leaves the list.

---

### Edge Cases

- **The student leaves the course or is removed from it**: they can no longer open the course's questions, like
  the rest of the course's content. The questions are kept. The teacher still sees them, marked "No longer
  enrolled", but can't reply, and they don't count as waiting. If the student enrolls again, everything is
  back.
- **The enrollment ends while the student is writing**: sending is refused with a message saying they are no
  longer enrolled.
- **The course is unpublished (Draft)**: enrolled students still see their questions but can't ask or follow up.
  The teacher can still reply, and both can still mark a question resolved.
- **The course is archived**: questions become read-only for both sides. Nobody can ask, write, correct, resolve
  or delete. If the course is restored, the Draft rules apply.
- **The course changes teacher while the former teacher is writing a reply**: sending is refused with "You no
  longer own this course" (027 FR-006), and the question stays as it was.
- **The course changes teacher, or the student leaves, within the 5 minutes before an email is sent**: the email is not
  sent (FR-029).
- **The course changed teacher after a question was answered**: each reply keeps the name of the teacher who wrote
  it. The new teacher can add their own replies but can't change the former teacher's.
- **The course's teacher is deactivated**: students can still ask. No notification is created for the deactivated
  teacher. The questions wait until an Admin assigns another teacher.
- **An Admin who is also the course's teacher** (a user can have both roles): they see the questions because they
  own the course, not because they are an Admin.
- **Both write at the same moment, or the teacher replies from two windows**: every message is kept, in the order it
  was received. The last one decides whether the question is waiting or answered.
- **The student deletes the question at the moment the teacher replies**: whichever comes first wins, and the other is
  refused with a message.
- **An FAQ entry or a document's name was changed after the question was asked**: the question shows the name it
  had when it was asked; opening it shows the item as it is now.
- **The chosen chat message only shared a document**: it can be chosen; the document's name stands in for the
  message text.
- **The student was removed from a live class but is still enrolled**: they can choose messages only from chats
  they can open today (004 FR-015).
- **The student has no display name, or no longer exists**: the teacher sees a translated "A student", never the
  email address.
- **A student sends very many questions**: at 20 waiting questions in one course, the next new question is refused until
  one is answered, resolved or deleted. Follow-ups are still possible.
- **A student sends many messages in a row in one question**: after 20 student messages without a reply in between, the
  next one is refused until the teacher replies.
- **The recording is deleted after a question pointed to a moment in it**: the question still shows the recording's name
  and the time.
- **The send action is repeated by a double click**: only one message is created.

## Requirements *(mandatory)*

### Functional Requirements

**Asking**

- **FR-001**: A student with an Active enrollment in a Published course MUST be able to send a text question to
  the course's teacher. Anyone else, or the same student in a course that is not Published, MUST be refused.
- **FR-002**: A question and a follow-up MUST each have 1 to 2,000 characters after trimming. They are plain text: line
  breaks are kept and nothing in them is run or shown as formatting.
- **FR-003**: A question MAY have at most one source, chosen when it is asked: a recording, a document, an FAQ entry or
  a chat message. The source MUST belong to the same course, and the student MUST be able to open it at the time of
  asking. Otherwise the question MUST be refused with a message about the source. Follow-ups and replies have no source.
- **FR-004**: A question MUST keep the kind and the name of its source as they were when it was asked: the
  session's title for a recording, the document's name, the FAQ entry's question, or, for a chat message, the
  session's title, the sender's name and the first 100 characters of the message.
- **FR-005**: When the source still exists and the reader may open it, the question MUST let them open it where
  the app shows it today. When it doesn't exist any more, the question MUST stay, with its source marked "No
  longer available". A question MUST NOT give anyone access to an item they couldn't open otherwise: when the
  source exists but the reader may not open it, opening it shows that item's own refusal.
- **FR-006**: A source that is a recording MAY have a time in it, from the beginning to the recording's length, to the
  second. A time outside that range MUST be refused. Opening such a source MUST start the recording at that time.
- **FR-007**: A student MUST NOT be able to ask a new question while 20 of their questions in that course are waiting,
  or to send more than 20 messages in a row in one question without a reply in between.

**Conversation**

- **FR-008**: The course's current teacher MUST be able to reply to any question of the course with a text of 1 to
  4,000 characters after trimming, plain text as in FR-002, any number of times.
- **FR-009**: The student who asked MUST be able to write follow-ups in their question, any number of times within
  FR-007, before or after a reply, while they have an Active enrollment and the course is Published.
- **FR-010**: Replying MUST be refused when the course is Archived, when the student no longer has an Active enrollment,
  or when the question was deleted.
- **FR-011**: Both MUST see all messages of the question, oldest first, each with its text, the time, and the display
  name of the person who wrote it.
- **FR-012**: A question MUST be "Waiting for an answer" after the student writes, "Answered" after the teacher writes,
  and "Resolved" after either of them marks it resolved. A new message in a resolved question MUST open it again.
- **FR-013**: The student who asked and the current teacher MUST be able to mark a waiting or answered question
  resolved, unless the course is Archived or the student no longer has an Active enrollment. If the question has a
  message the person hasn't been shown yet, the request MUST be refused and the new message shown.
- **FR-014**: A teacher MUST be able to correct a reply they wrote themselves, while they own the course, unless the
  course is Archived or the student no longer has an Active enrollment. The latest text is shown with an "Edited" mark
  and time. Earlier versions are not kept, and the question's state does not change. Students can't edit their messages.

**Privacy**

- **FR-015**: A question, its source, its messages, and the fact that it exists MUST be visible only to the student who
  asked it and to the teacher who owns the course at that moment.
- **FR-016**: Admins MUST NOT be able to see, count, reply to, resolve, change or delete questions. The Admin role gives
  no access here, unlike most course content. Screens, lists, counts and the Admin dashboard (028) MUST NOT show them
  anything about questions.
- **FR-017**: When a course changes teacher (027), the new teacher MUST get access to all of its questions with all
  their messages, whatever their state, and the former teacher MUST lose it immediately.
- **FR-018**: The question form MUST tell the student, before they send, that the course's teacher can read the
  question, including a new teacher if the course gets one, and that other students and Admins can't.
- **FR-019**: The text of questions, follow-ups and replies MUST NOT appear in notifications, emails or the system's
  activity and error records.
- **FR-020**: A refused request MUST NOT reveal whether a question exists to someone who may not see it.

**Finding questions**

- **FR-021**: The student MUST see their own questions in a course, the one with the latest message first, each with its
  state.
- **FR-022**: The teacher MUST see all questions of a course they own: waiting ones first, the longest waiting first,
  then the others, the one with the latest message first. They MUST be able to show only waiting, answered or resolved
  questions. The tab MUST show how many are waiting.
- **FR-023**: Questions of students without an Active enrollment MUST be marked "No longer enrolled" for the
  teacher, MUST NOT be included in the number waiting, and MUST be listed after the waiting ones.
- **FR-024**: Long lists of questions and long conversations MUST be loaded in parts.

**Deleting**

- **FR-025**: A student with an Active enrollment MUST be able to delete their own question, with all its messages, while
  it has no reply and the course is not Archived, after confirming. The deletion is final. Teachers can't delete
  questions, and nobody can delete a single message.

**Notifications**

- **FR-026**: A new question or follow-up MUST notify the course's current teacher, in the same save as the message.
  Student messages in the same course within 5 minutes MUST be combined into one unread notification with a count and at
  most one email, with the rules of 025 FR-005 and FR-006.
- **FR-027**: A reply MUST notify the student who asked, in the same save as the reply. Replies to the same question
  within 5 minutes MUST be combined in the same way. Correcting a reply, marking a question resolved and deleting a
  question MUST NOT notify anyone.
- **FR-028**: Both notifications MUST follow the existing rules: the bell and Notifications page (011), live
  delivery with toast and sound (022), email copies under the existing email preference, in the recipient's
  preferred language with an unsubscribe link (011 FR-005, FR-006, FR-010), and deletion after 180 days
  (011 FR-009). Opening one MUST open the course on its Questions tab.
- **FR-029**: Refused messages MUST NOT create notifications or emails. Deactivated users MUST NOT receive them. Nobody
  receives them for being an Admin; an Admin who owns the course as its teacher receives them as the teacher. An email
  MUST NOT be sent to a teacher who no longer owns the course, to a student who no longer has an Active enrollment, or
  about questions that were all deleted before it was due. In-app notifications already delivered stay in the list; they
  name the course and at most the student, never the text, and open nothing the person can't see.

**General**

- **FR-030**: All new text (tab, form, states, messages, notifications and emails) MUST be available in en, ro and
  ru, with correct plural forms. What students and teachers write is shown as written and is not translated.

### Key Entities *(include if feature involves data)*

- **Question** (NEW): belongs to one course and one student. Holds its state, the time of the latest message, its
  messages, and optionally one source. States: Waiting, Answered, Resolved.
- **Question message** (NEW, part of a question): the text, who wrote it (the student, or the teacher at that time), the
  time, and for a reply the time of the last correction if any. The first message is the question itself.
- **Question source** (NEW, part of a question): the kind (recording, document, FAQ entry, chat message), which
  item it is, its name when the question was asked, and for a recording optionally a time in it.
- **Notification** (existing, 011): two new types, "student question" (for the teacher; course, latest student's name,
  whether the latest message is a question or a follow-up, number of messages) and "question answered" (for the student;
  course, number of replies).
- **Recording, course material, FAQ entry, chat message, course, enrollment** (existing): only read; none changes.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| Ask a question | ❌ | ❌ | enrolled only | Active enrollment; course Published |
| See a question and its messages | ❌ | own courses only | own questions only | Teacher: course.TeacherId == current user. Student: asked it and has an Active enrollment |
| Write a follow-up | ❌ | ❌ | own questions only | Active enrollment; course Published |
| Reply to a question | ❌ | own courses only | ❌ | course.TeacherId == current user; course not Archived; the student's enrollment is Active |
| Correct a reply | ❌ | own replies in own courses | ❌ | Wrote the reply; otherwise as for replying |
| Mark a question resolved | ❌ | own courses only | own questions only | Course not Archived; the student's enrollment is Active |
| Delete a question | ❌ | ❌ | own questions only | No reply yet; Active enrollment; course not Archived |
| See how many questions are waiting | ❌ | own courses only | ❌ | course.TeacherId == current user |
| Receive "student question" | ❌ | ✅ | ❌ | The course's teacher at the time of the message |
| Receive "question answered" | ❌ | ❌ | ✅ | The student who asked |

**What this means for Admins**: the user asked that only the course's teacher and the student who asked can see a
question. This is a deliberate exception to the platform's usual rule that Admins can do what a course's teacher
can. An Admin doesn't see questions on the course management page or anywhere else. An Admin can still move a
course to another teacher, which gives that teacher access to its questions. An Admin who also has the Teacher role
and owns the course reads its questions as its teacher. If they assigned the course to themselves, the course's
teacher-change history records it (027 FR-015).

## Business Rules & State Transitions *(include if the feature changes entity status)*

| From | The student writes | The teacher writes | Either marks resolved |
|------|--------------------|--------------------|-----------------------|
| (new) | Waiting | — (only students start a question) | — |
| Waiting | Waiting | Answered | Resolved |
| Answered | Waiting | Answered | Resolved |
| Resolved | Waiting | Answered | Resolved (no change) |

- **BR-001**: The person who wrote last decides the state: Waiting after the student, Answered after the teacher.
  Marking resolved overrides that until the next message. Marking a resolved question resolved again changes nothing.
- **BR-002**: Only a question without any reply can be deleted, whatever its state, and only by the student who asked
  it. Deleting one that has a reply is refused as a conflict. If a reply and a deletion happen at the same moment, the
  first one wins and the other is refused.
- **BR-003**: What is allowed depends on the course's status. A refusal because of the status is a conflict.

| Course status | Ask or follow up | Reply or correct | Mark resolved | Delete (no reply yet) | Read |
|---------------|------------------|------------------|---------------|-----------------------|------|
| Published | ✅ | ✅ | ✅ | ✅ | ✅ |
| Draft (unpublished) | ❌ | ✅ | ✅ | ✅ | ✅ |
| Archived | ❌ | ❌ | ❌ | ❌ | ✅ |

- **BR-004**: An enrollment that isn't Active hides the questions from the student and makes them read-only for the
  teacher. It never deletes them.
- **BR-005**: Access follows who owns the course now, not who owned it when the question was asked.
- **BR-006**: Being Admin never gives access to a question.

## API Surface *(include if the feature exposes or changes HTTP behavior)*

| Operation | Who | Outcome on success | Failure outcomes |
|-----------|-----|--------------------|------------------|
| Ask a question | Student (Active enrollment) | Question created as Waiting; teacher notified | Not found, Not enrolled, Course not Published, Invalid text, Invalid source or time, Too many waiting |
| List questions of a course | Student (own), Teacher (owner) | A page of questions with state and source; for the teacher also the number waiting | Not found |
| Read a question's messages | Student (who asked), Teacher (owner) | A page of messages | Not found |
| Write a follow-up | Student (who asked) | Message added; question Waiting; teacher notified | Not found, Course not Published, Invalid text, Too many in a row |
| Reply to a question | Teacher (owner) | Message added; question Answered; student notified | Not found, Invalid text, Student not enrolled, Course Archived |
| Correct a reply | Teacher (owner, who wrote it) | Text replaced, marked edited | Not found, Not your reply, Invalid text, Student not enrolled, Course Archived |
| Mark a question resolved | Student (who asked), Teacher (owner) | Question Resolved | Not found, New message since, Student not enrolled, Course Archived |
| Delete a question | Student (who asked) | Question and its messages removed | Not found, Already has a reply, Course Archived |

Anyone who may not see a question, an Admin included, gets "not found" whatever they try (FR-020). Asking is the one
exception: in a Published course, which every signed-in user can see, anyone without an Active enrollment gets "not
enrolled". It says nothing about any question. The choice of a source uses the existing lists of recordings,
materials, FAQ entries and session chats.

## Data & Migrations *(include if the feature stores new data)*

- **New or changed data**: questions with their messages, state and optional source; two new notification types.
- **Existing data**: unchanged. Courses start with no questions.
- **Retention / deletion**: questions and their messages are kept as long as the course, also after the student
  leaves. A question the student deletes is removed for good. A course with questions can't be deleted, because it
  has had an enrollment (001 FR-014a). Deleting a source never deletes a question. Notifications follow 011 FR-009.

## Frontend Experience *(include if the feature has UI)*

- **Screens / routes affected**:
  - The enrolled student's course page (021): a fifth tab, Questions, after FAQ, with the student's questions and
    "Ask a question". This adds to the four tabs of 021 FR-006.
  - The course management page (007): a Questions tab with the number waiting, for the owning teacher only.
  - The bell, the Notifications page and the toast: the two new notification types.
- **Who sees it**: students with an Active enrollment and the owning teacher. An Admin who opens a link to the
  Questions tab gets the page's default tab, as for an unknown tab.
- **Form**: the text with a character count, an optional source picker, with a time field for a
  recording, and the privacy note (FR-018). Text that couldn't be sent is never lost.
- **Question view**: the source, the messages oldest first with the two sides told apart by more than color, a box to
  write in, and "Mark as resolved". States are shown as "Waiting for an answer", "Answered" and "Resolved".
- **Empty / loading / error states**: student: "You haven't asked anything in this course yet", with "Ask a
  question". Teacher: "No questions yet", and "No questions are waiting" when the filter finds nothing. Loading
  placeholders and the existing error message with Retry. In a Draft or Archived course, a short note explains why
  writing is off.
- **Accessibility**: the tab, the form and the picker work with the keyboard alone and are announced by screen
  readers, as in 021 FR-010.
- **Localization**: en, ro and ru. Wording examples: "Ana Popescu asked a question in Algebra 101", "Ana
  Popescu wrote back in Algebra 101", "3 new messages from students in Algebra 101", "Your question in Algebra 101 was
  answered".

## Realtime Behavior *(include if the feature touches live classrooms)*

- **Live updates**: both notifications arrive live (022). An open Questions tab shows new questions, messages and states
  when the person opens the notification, comes back to the browser tab or reloads the page.
- **Audio/video**: none. The live classroom and its chat don't change.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: An enrolled student can send a question without a source in under 1 minute from opening the course,
  and with a source in under 2 minutes.
- **SC-002**: A teacher gets from the notification to the course's questions in one click, and can reply without
  leaving the Questions tab.
- **SC-003**: In access checks with the student who asked, another enrolled student, a withdrawn student, the owning
  teacher, a former teacher, another teacher, an Admin and a signed-out visitor, only the student who asked and the
  owning teacher can read a question or learn that it exists: 0 exceptions.
- **SC-004**: 100% of accepted student messages are covered by a new or updated notification for the active teacher, and
  100% of accepted replies by one for the student. 0 refused attempts create any.
- **SC-005**: A person with the app open sees the notification within 5 seconds in at least 95% of cases.
- **SC-006**: 0 notifications, emails or activity records contain the text of a question, a follow-up or a reply.
- **SC-007**: 100% of questions whose source was deleted can still be read and still name the source.
- **SC-008**: When a question points to a moment in a recording, opening it starts playback within 2 seconds of that
  moment in the recording.
- **SC-009**: When 10 student messages arrive in one course within 5 minutes and the teacher hasn't opened the
  notification, the teacher has at most 1 notification and 1 email for them.
- **SC-010**: All new text is shown in the user's language in en, ro and ru, with no untranslated text.

## Assumptions

- **One student and one teacher per conversation.** Nobody else can be added to it.
- **At most one source per question**, chosen when asking, and a chat source is a single message. The user's "chat
  messages" is read as the kind of source, not as choosing several messages at once.
- **The time in a recording is typed by the student.** A button that takes it from the player is out of scope.
- **The source is picked in the question form.** "Ask about this" buttons on the recording, document, FAQ and chat
  screens are out of scope.
- **"Teacher of the course" is the current owning teacher.** A course has one teacher (002), so questions follow the
  course when it changes hands (027).
- **A student without an Active enrollment can't open their old questions** (Clarifications 2026-12-13), as with the
  course's other content.
- **The limits**: 2,000 characters for a student's message and 4,000 for a reply match today's chat message and FAQ
  answer limits. The limits of 20 waiting questions and 20 messages in a row are chosen defaults against flooding a
  teacher.
- **No read receipts or "typing" marks.** The state shows whose turn it is.
- **Questions are handled per course.** A single list across all of a teacher's courses is out of scope.
- **Out of scope**: publishing a question to the FAQ, attachments, marking replies as helpful, reminders about
  waiting questions, reporting a message to an Admin, conversations started by the teacher, and
  questions from Teachers or Admins.
- **Privacy applies to the app, its notifications and its records.** People who run the servers and the database are
  outside this rule.

### Future direction: audio (not in scope)

Later, questions and replies may be recorded as audio. This feature doesn't record, store or play audio, and shows no
audio control. So that audio can be added without reworking this feature:

- The rules on who may ask, reply and read, the states, the sources and the notifications don't depend on the
  content being text.
- Each message is a separate piece of content, so later one conversation can mix text and audio messages.
- Messages written now stay readable as text after audio is added.
- Notifications never quote the content, so they need no new wording for audio.

The audio feature will need its own spec for length, formats, storage, virus checks, transcripts and accessibility.
