# Research: Course Invitations

**Feature**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Date**: 2026-12-05

Each decision lists what was chosen, why, and what else was considered. Once these were settled, the
Technical Context had no open "NEEDS CLARIFICATION" items.

## R1. Delivery before email (009) and notifications (011)

**Decision**: Build 008 now without email or in-app notifications.
- **Email invitations**: each new invitation's link (`/catalog/{courseId}?invitation={token}`) is
  returned once in the send response. The Invitations tab shows a "Copy link" button next to each
  invited row.
- **Invitations to registered students**: the student finds them on the "My invitations" page
  (`/invitations`), with a count on the dashboard and in the sidebar. Every invitation also gets a
  token and a link the teacher can share.
- **Hook point**: once `SendCourseInvitationsCommandHandler` has built the invitations and before it
  saves, it has one marked step: "deliver". Today the step does nothing.
  - 009 adds `IEmailOutbox.Queue(...)` there, so an email is stored in the same save (009 FR-002).
  - 011 adds `INotificationPublisher` there for `InvitationReceived` (011 FR-004).
  - Job payloads must not carry tokens (015 `IJob` rule), and they don't: 009's job carries only the
    email ID. The token is in `OutboxEmail.ModelJson` until 009 sets it to null on Sent or Failed
    (spec FR-007).

FR-010, FR-011 and the "from the email link" part of SC-002 stay open. They are recorded in the
spec's Known Gaps when 008 is implemented.

**Update 2026-12-06**: 009 and 011 were built before 008, so the "deliver" step queues the email and
publishes `InvitationReceived` in the same save. FR-010, FR-011 and SC-002 are no longer open; see the
spec's Implementation Notes.

**Rationale**: Inviting, accepting, declining, revoking and expiring don't depend on how the message
arrives. 015's job runner is already built, but 009 (outbox, SMTP, templates in three languages) and
011 (notification store, bell, polling) are each features of their own. With a copyable link, teachers
can reach people through their own channels today.

**Alternatives considered**:
- Build 009 first and then 008: correct order, but it blocks the 007 Invitations tab and 002 FR-006d on
  a mailer.
- A minimal SMTP sender inside 008: duplicates 009's outbox and retry design, and would be thrown away.
- Store the plain token so the link can be shown again later: breaks FR-007.

## R2. Tokens

**Decision**:
- **Generation**: 32 bytes from `RandomNumberGenerator`, encoded as base64url without padding (43
  characters).
- **Storage**: the lowercase hex SHA-256 of the token, in `TokenHash` (64 characters, unique index).
  Lookups hash the incoming token and search by hash.
- **Code**: a static `InvitationTokens` class in `Application/CourseInvitations`, with `Create()`
  returning `(token, hash)` and `Hash(token)`.
- **Malformed tokens**: anything that isn't 43 base64url characters is rejected before any database
  access. It is reported as "not found" on the preview, and "not valid" on enroll.

**Rationale**: 256 bits can't be guessed, and SHA-256 without a salt is enough for a random secret: no
dictionary applies. `System.Security.Cryptography` is part of the BCL, so Application gains no
framework reference (Principle I).

**Alternatives considered**:
- ASP.NET Data Protection tokens: they would need an Infrastructure service and key management, and
  the token would still need storing for revocation.
- A GUID: only 122 bits, and some GUID versions are predictable.

## R3. Enrolling with an invitation (002 FR-006d)

**Decision**: `POST /api/courses/{id}/enrollments` takes an optional body `{ invitationToken?: string }`.
`EnrollStudentCommand` gains `InvitationToken`. The handler then:

1. Runs today's checks first: Student role, course exists, course Published, not already Active.
2. **With a token**: looks it up by hash.
   - The handler returns `InvitationNotValid` (409) when any of these holds:
     - the token is unknown
     - it belongs to another course
     - it isn't usable (R4)
   - When the invitation targets another student, or an email that isn't the user's (compared
     ignoring case), the handler returns `InvitationForAnotherUser` (403). Its text is "This invitation
     is for another email address." (US2 scenario 5).
3. **Without a token**: looks for a usable Pending invitation for this course whose `StudentId` is the
   user, or whose `Email` is the user's normalized email.
   - With "My invitations", the student enrolls from the course page without a token.
   - A person who registered with the invited address before opening the link also gets the
     invitation (Edge Cases).
   - Finding none is not an error: enroll follows today's rules.
4. **When an invitation applies**:
   - A removal block is lifted (`LiftRemovalBlock`), and the enrollment is reactivated or created.
   - `invitation.Accept(now)` runs.
   - All of this happens in one `SaveChangesAsync`.
5. **When none applies**: the FR-006c block still answers 409 as today.

The user's email comes from `IIdentityService.FindByIdAsync`, because `ICurrentUser` has only the ID and
roles. Step 3 matches by email too, so the lookup runs once on every Student enroll that passes step 1.
It's a single primary-key read.

**Rationale**: One enroll path keeps 002's rules in one place, and the spec says accepting means
enrolling. Matching without a token means a student who was invited in the app never has to handle a
token.

**Alternatives considered**:
- A separate `POST /api/me/invitations/{id}/accept`: it would be a second path into enrollment, and the
  spec rejects enroll-on-accept.
- Requiring the token for every invitation: "My invitations" has no token to give, because the server
  keeps only the hash.

## R4. When an invitation is usable

**Decision**: An invitation is usable when all of these hold:
- its stored status is Pending
- its course is Published
- the course has no session that is Live or Completed (`ICourseSessionRepository.HasStartedSessionAsync`;
  a Cancelled session never started)

`InvitationValidity` computes this in one place. Enroll, decline, preview and both listings use it. A
stored Pending invitation that fails this check is shown and treated as Expired, or as Revoked when the
course isn't Published.

**Rationale**: The status changes in R5 cover the normal case. This check also covers the race where a
send commits right after a start, and invitations written before this feature's handler changes
(Edge Cases: "any invitation found Pending afterwards is treated as Expired when used").

**Alternatives considered**: a recurring job that expires leftovers. It isn't needed, because nothing
expires by clock time. 015 stays unused here until 009.

## R5. Revoke and expire in the same save

**Decision**:
- `UnpublishCourseCommandHandler` and `ArchiveCourseCommandHandler` load the course's Pending
  invitations through `ICourseInvitationRepository.GetPendingByCourseForUpdateAsync` and call
  `Revoke(now)` on each, before their single save. Archive already cancels sessions the same way.
- `StartCourseSessionCommandHandler` calls `Expire(now)` on the course's Pending invitations before its
  save. This runs on every start: after the first one there are none left, so it costs one indexed
  query.
- A revoke or expire never fails the course or session command.

**Rationale**: 001 FR-019 and 003 FR-017 say "in the same save". The handlers already use the unit of
work, and the course concurrency token still decides races with archive (001 FR-006a).

**Alternatives considered**:
- A bulk `ExecuteUpdate`: it runs outside the unit of work, so it isn't in the same transaction
  without extra plumbing.
- Domain events: the codebase has no domain-event dispatcher yet.

## R6. Sending: checking every recipient

**Decision**: `SendCourseInvitationsCommand(CourseId, StudentIds, Emails)`. The handler works in this
order, with a fixed number of queries:

1. **Access**:
   - The caller must be a Teacher and own the course. Otherwise `Forbidden`, which also covers Admins
     (FR-001).
   - An unknown course gives `NotFound`.
   - The course must be Published (`CourseNotPublished`) and have no started session (`CourseStarted`).
2. **Normalize**:
   - Emails are trimmed and lowercased with the invariant culture.
   - Duplicates are removed within the emails and within the IDs.
   - Invalid emails are recorded as `invalidEmail`. The rule: FluentValidation `EmailAddress`, at most
     256 characters.
3. **Resolve emails**: `IIdentityService.FindByEmailsAsync(normalized)` returns the matching accounts.
   - An address of an Active Student becomes a student target (US2 scenario 2).
   - An address of any other account becomes `notAStudent`.
   - An unknown address stays an email target.
4. **Resolve IDs**: student IDs that aren't Active Students become `notAStudent`. One call through
   `FindByIdsAsync` covers all of them.
5. **Merge**: a student reached both by ID and by email is one target. The first input row reports the
   outcome, and the second reports the same outcome.
6. **Classify**: one query each loads Active enrollments and existing invitations (any status) for the
   targets' student IDs and emails. A target is then one of:
   - `alreadyEnrolled`: an Active enrollment
   - `alreadyInvited`: a Pending invitation by its student ID or by its email
   - `declined`: a Declined invitation by its student ID or by its email (FR-006)
   - `invited`: none of these
7. **Daily limit**: see R7.
8. **Create**: `CreateForStudent` or `CreateForEmail`, each with a fresh token (R2). Then the "deliver"
   step (R1) and one save.

The response lists one row per input recipient, in input order, with the `link` on `invited` rows
(R1). Skipped rows never fail the request (FR-004).

**Rationale**: The work is bounded: at most 50 recipients and about six queries, which meets SC-001.
Merging both inputs on the student keeps FR-005 true per person, not only per key.

**Alternatives considered**: one command per recipient. It means 50 round trips and 50 saves, and the
result report gets harder.

## R7. Daily limit (FR-013)

**Decision**:
- **What counts**: invitations created for the course since 00:00 UTC of the current day
  (`CountCreatedSinceAsync(courseId, dayStart)`), using the `(CourseId, CreatedAt)` index.
- **Over the limit**: when the new `invited` count would push the total past 200, the whole request is
  refused with `DailyLimitReached` → 429 and nothing is saved. The ProblemDetails carries
  `remainingToday` so the UI can say how many are left.
- **Request size**: more than 50 recipients in one request (IDs plus emails, before removing
  duplicates) is a validation error → 400.

**Rationale**: A calendar day is easy to explain ("200 per day, resets at midnight UTC"). Refusing the
whole request avoids a partial send that the teacher must untangle.

**Alternatives considered**:
- A rolling 24 hours: harder to explain.
- The ASP.NET rate limiter: it counts requests, not invitations, and doesn't survive restarts or work
  across instances.

## R8. Two sends at once

**Decision**: Filtered unique indexes enforce FR-005 in the database:
- `(CourseId, StudentId)` where Pending and `StudentId` is set
- `(CourseId, Email)` where Pending and `Email` is set

When two sends race, the later save hits `UniqueConstraintViolationException`, which the existing
infrastructure already translates. The handler answers `ConcurrentChange` → 409 "Invitations changed
while sending. Try again." and nothing is saved. A retry then reports `alreadyInvited` for the
recipients that the other send covered.

**Rationale**: It's correct under any number of API instances, and the retry is simple.

**Alternatives considered**: a lock on the course row while sending. It would serialize sends to one
course, and the uncommon race doesn't need that.

## R9. Student search (FR-014)

**Decision**:
- **Endpoint**: `GET /api/students?search&page&pageSize`, policy `TeacherOrAdmin`. It's a new query,
  `Identity/UseCases/Queries/SearchStudents/`.
- **Validation**: the search must be 3–256 characters after trimming; otherwise 400. The page size is
  1–50, default 20.
- **Matching**: `IIdentityService.SearchStudentsAsync` returns users who:
  - are in the Student role
  - are active (not deactivated, 005)
  - have a display name containing the text (ignoring case), **or** a `NormalizedEmail` equal to the
    uppercased text
- **Order**: by display name, then ID.
- **Fields**: each item has `id`, `displayName` and `avatarUrl`. `avatarUrl` stays `null` until 014
  adds profile images. Email is never returned.

**Rationale**: The existing `ListAsync` matches email substrings. For a teacher that would reveal
addresses one letter at a time, so this needs its own method. Exact matching lets a teacher find a
student whose address they already know (spec Assumptions).

**Alternatives considered**: reusing `GET /api/users` with a role filter. It's AdminOnly, returns
emails, and matches substrings.

## R10. Public preview of a token

**Decision**:
- **Endpoint**: `GET /api/invitations/{token}`, `AllowAnonymous`.
- **Response**: `courseId`, `courseTitle`, `teacherDisplayName`, `isUsable` (R4) and `kind`
  (`student` or `email`). It never includes the invited email or student, or the invitation ID.
- **Unknown or malformed tokens**: 404.
- **Rate limit**: the new `InvitationRateLimiting` policy, a fixed window of 30 requests per minute per
  client IP, the same pattern as `CatalogRateLimiting`.

**Rationale**: The catalog page needs the banner "You were invited by {teacher}" before login. The
token can't be guessed (R2), and the rate limit stops bulk probing all the same.

**Alternatives considered**: showing the banner only after login. That breaks US2 scenario 3 for people
who don't have an account yet.

## R11. Who may do what (FR-001)

**Decision**:
- **Send, list and revoke**: the caller must be in the Teacher role, and `course.TeacherId` must equal
  their ID. Admins get `Forbidden` (403), even though they can manage the course otherwise.
- **My invitations and decline**: the caller must be in the Student role, and the invitation must match
  their ID or normalized email. Otherwise `NotFound` (404), so another student's invitation can't be
  probed by ID.

**Rationale**: The spec's access table. A 404 on someone else's invitation follows the 002 practice for
enrollments.

## R12. "My invitations"

**Decision**:
- **Endpoint**: `GET /api/me/invitations` returns the caller's **usable** invitations (R4), matched by
  `StudentId` or `Email`, newest first, at most 50, without paging.
- **Fields**: each item has `invitationId`, `courseId`, `courseTitle`, `teacherDisplayName` and
  `sentAt`.
- **Count**: the dashboard and sidebar use this list's length.
- **Decline**: `POST /api/me/invitations/{invitationId}/decline` returns 204; an invitation that isn't
  Pending gets 409.
- **Declining an invitation by email**: it blocks both that email and, through the merge in R6 step 6,
  the student behind it.

**Rationale**: A student rarely has more than a few invitations, and showing only usable ones keeps
dead ones out of the way.

## R13. Frontend

**Decision**:

**Invitations tab (007 `CourseManagementView`)**
- **Who**: shown only to the course's teacher, not to Admins (FR-001), and added as one entry in the
  007 tab table.
- **Contents**: the invitation list with a status filter, Revoke on Pending rows (with a confirmation),
  and an "Invite" button.
- **Closed state**: when the course isn't Published, or has a Live or Completed session, the button is
  replaced by "Invitations are closed because the course has started" (or "…isn't published").

**Invite dialog**
- **Inputs**: a student picker (multi-select search, at least 3 characters, 300 ms debounce, display
  name and avatar initials) and an email box.
- **Email box**: one address per line, or separated by commas, semicolons or spaces. `email-list.ts`
  splits it, removes duplicates and counts the addresses, and the dialog shows the total against 50.
- **After sending**: a results table with the translated outcome per row, and "Copy link" on `invited`
  rows.

**"My invitations" page (`/invitations`)**
- **Who**: Students only.
- **Contents**: a card per invitation with "View course" (to `/catalog/{courseId}`) and "Decline" (with
  a confirmation).
- **Navigation**: a sidebar item with the count, and a dashboard card when the count is above 0.

**Catalog course page (006)**
- **Banner**: with `?invitation=`, it calls the preview and shows "You were invited by {teacher}", or
  "This invitation is no longer valid".
- **Not signed in**: Log in and Register keep the full URL, including the token, as `returnTo`.
- **Enroll**: sends the token. On 409 `InvitationNotValid` it shows the message and offers a normal
  enroll without the token; on 403 it shows the other-email message.
- **Without a token**: enroll still matches by ID or email (R3), so "View course" from "My invitations"
  works.

**Rationale**: Each piece lives where the spec's Frontend section puts it, using 007's dialog, toast,
badge and error-mapping parts.

## R14. Reassigned courses

**Decision**: When an Admin reassigns a course (001 FR-006b), its invitations stay as they are.
`InvitedByTeacherId` keeps the teacher who sent each one, and the new owner sees and can revoke them.
Previews and "My invitations" show the sender's display name.

**Rationale**: An invitation is a record of who invited whom. Revoking on reassignment isn't in the
spec and would surprise invitees.

## R15. Display names in lists

**Decision**: `IUserProfileRepository` gains `GetDisplayNamesAsync(IReadOnlyCollection<Guid>)`, which
returns a dictionary. The course invitation list uses it for student recipients and for the sender,
and "My invitations" uses it for teachers. Email recipients show the email as typed: the teacher
entered it, so it isn't a 014 leak. An invitation by email that resolved to a student shows that
student's display name.

**Rationale**: One query per page instead of one per row.

## R16. Error texts

**Decision**: Every conflict uses a fixed English ProblemDetails `detail`, listed in the contract. The
frontend maps each one to a translation key in `lib/problem-messages.ts` (007 R3), and unknown texts
fall back by status. New action group: `invitations`.

**Rationale**: It's the mechanism that 007 already ships with. Stable codes are still a recorded 007
gap.
