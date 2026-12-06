# Quickstart: Validate 017

## Prerequisites

- Compose services running, including LiveKit and ClamAV.
- API and web started (`.claude/launch.json` `api` and `web`).
- Accounts: teacher1 with a Published course, two students (student1, student2) actively enrolled in it,
  student3 not enrolled. Passwords come from user secrets; sign in through the browser.
- Two browser windows (or one normal and one private) to act as two users; a webcam or the browser's fake
  device (`--use-fake-device-for-media-stream` in Chromium).

## Automated checks

```powershell
dotnet format EducationPlatform.slnx --verify-no-changes
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
```

From `frontend/education-platform-web`:

```powershell
npm run lint
npm run build
npm test
```

## Scenarios

### S1. Teacher goes live (US1)

1. As teacher1 start a session in its start window. Expected: Join session appears on the session and
   on the Schedule without reloading.
2. Choose Join session. Expected: preview with camera, microphone meter and pickers.
3. Enter with camera and microphone on. Expected: own tile shows; REC badge if recording is on.
4. Share the screen, then stop. Expected: the share shows and disappears for another participant
   within 2 seconds.
5. Leave, then Join again. Expected: back in; the session stayed live.
6. Deny camera access in the browser and Join. Expected: explanation, and Enter still works.

### S2. Chat (US2)

1. With teacher1 and student1 in the room, send messages both ways. Expected: each appears on the other
   side within 1 second, in order.
2. Try a 2,001-character message. Expected: refused, text kept.
3. Reload the student's page. Expected: earlier messages shown.
4. Stop the API for 10 seconds and start it again. Expected: "Reconnecting…", then back with any
   messages sent meanwhile.

### S3. Students (US4)

1. When teacher1 starts a session, student1 gets "{session} in {course} is live" in the bell within
   60 seconds, with no email in Mailpit. Its link opens the classroom.
2. student1 joins from the course page. Expected: sees and hears the teacher; camera and microphone
   buttons disabled with "Ask the teacher to allow you".
3. student3 opens `/classrooms/<id>`. Expected: no access message; no Join on their pages.
4. student1 raises a hand. Expected: the teacher sees it within 2 seconds and can lower it.
5. The teacher allows student1, who turns the camera on. Expected: teacher and student2 see student1.
6. The teacher stops the permission. Expected: student1's tracks stop.
7. Withdraw student2 from the course (as teacher or student2) while in the room. Expected: student2 is
   disconnected and can't rejoin.

### S4. Documents (US3)

1. As teacher1 in the room, upload a PDF from the chat. Expected: a card "Checking…" for everyone within
   1 second, then "Open" within 2 minutes; the file is in the course's Materials.
2. Pick an existing Clean material. Expected: card openable at once; student1 can open it.
3. Upload the EICAR test file. Expected: card turns "Rejected"; the teacher is told.
4. Try a 30 MB file. Expected: refused before upload.
5. As student1, look for a share button. Expected: none.

### S5. Moderation (US5)

1. Open Participants. Expected: names, hands and publishing state, live.
2. Remove student1. Expected: "You were removed"; Join refused for the rest of the session.

### S6. End and View chat

1. Finish the session as teacher1. Expected: everyone sees "This session has ended"; chat read-only.
2. On the course page, as teacher1, student2 (re-enrolled) and an Admin, choose View chat on that
   session. Expected: the messages and cards, read-only.
3. A completed session without messages shows no View chat.

### S7. Translations

Repeat S1 step 2, S2 step 2 and S4 step 1 in Română and Русский. Expected: no untranslated key.
