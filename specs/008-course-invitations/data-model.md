# Data Model: Course Invitations

**Feature**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Date**: 2026-12-05

## Entities

### CourseInvitation (new, `Domain/Entities/CourseInvitation.cs`)

| Field | Type | Rules |
|-------|------|-------|
| `Id` | `Guid` | Primary key |
| `CourseId` | `Guid` | Required; FK to `Courses`, Restrict |
| `InvitedByTeacherId` | `Guid` | Required; FK to `AspNetUsers`, Restrict; the course's teacher at send time (research R14) |
| `StudentId` | `Guid?` | FK to `AspNetUsers`, Restrict. Exactly one of `StudentId` and `Email` is set (FR-003) |
| `Email` | `string?` | Trimmed and lowercased (invariant culture); 3–256 characters; a valid address. Set only for people without a Student account at send time |
| `TokenHash` | `string` | Required; 64 lowercase hex characters (SHA-256 of the token, research R2); unique |
| `Status` | `InvitationStatus` | Stored as `int`; starts as `Pending` |
| `CreatedAt` | `DateTimeOffset` | Required; `timestamp with time zone` |
| `RespondedAt` | `DateTimeOffset?` | Set by every transition out of Pending (accepted, declined, revoked or expired) |

**Factories**:
- `CreateForStudent(courseId, invitedByTeacherId, studentId, tokenHash, createdAt)`
- `CreateForEmail(courseId, invitedByTeacherId, email, tokenHash, createdAt)`

Both throw `ArgumentException` when:
- an ID is empty
- the token hash isn't 64 hex characters
- the email is blank, too long, or not already normalized (lowercase and trimmed)

**Methods**: `Accept(at)`, `Decline(at)`, `Revoke(at)` and `Expire(at)`.
- Each sets `Status` and `RespondedAt`.
- Each throws `InvalidOperationException` when the invitation isn't Pending (BR-001, BR-002).
- Handlers check first and return a 409 error value, so the exception is only a guard.

**Helpers**:
- `bool IsFor(Guid userId, string normalizedEmail)`: true when `StudentId` equals the user, or `Email`
  equals the email.

### InvitationStatus (new, `Domain/Enums/InvitationStatus.cs`)

`Pending = 1`, `Accepted = 2`, `Declined = 3`, `Revoked = 4`, `Expired = 5`.

## Table and indexes (`CourseInvitations`, migration `AddCourseInvitations`)

| Index | Columns | Kind | Purpose |
|-------|---------|------|---------|
| `IX_CourseInvitations_TokenHash` | `TokenHash` | unique | Token lookup (research R2) |
| `IX_CourseInvitations_CourseId_StudentId_Pending` | `CourseId, StudentId` | unique, filter `"Status" = 1 AND "StudentId" IS NOT NULL` | FR-005, research R8 |
| `IX_CourseInvitations_CourseId_Email_Pending` | `CourseId, Email` | unique, filter `"Status" = 1 AND "Email" IS NOT NULL` | FR-005, research R8 |
| `IX_CourseInvitations_CourseId_CreatedAt` | `CourseId, CreatedAt` | plain | Owner list, newest first; daily count (research R7) |
| `IX_CourseInvitations_StudentId_Status` | `StudentId, Status` | plain | "My invitations" by ID |
| `IX_CourseInvitations_Email_Status` | `Email, Status` | plain | "My invitations" and auto-match by email |

There is also a check constraint
`CK_CourseInvitations_Target`: `("StudentId" IS NULL) <> ("Email" IS NULL)` (FR-003).

`Email` uses `varchar(256)` and `TokenHash` uses `char(64)`. Existing data: none. Retention: rows are
kept for history.

## Status transitions (BR-001)

```text
            ┌──accept (enroll with it, R3)──▶ Accepted
            ├──decline (student)───────────▶ Declined
Pending ────┼──revoke (owner, unpublish, archive)──▶ Revoked
            └──expire (first session start)──▶ Expired
```

Every state except Pending is final. Any other transition returns 409 `NotPending`.

## Validity (research R4)

An invitation is **usable** when its status is Pending, its course is Published, and the course has
no Live or Completed session.

What a stored status is shown as:

| Stored | Course | Shown as |
|--------|--------|----------|
| Pending | Published, nothing started | Pending |
| Pending | Published, a session started | Expired |
| Pending | Draft or Archived | Revoked |
| any other | — | as stored |

## Application read models

### SendCourseInvitations

**Input** (`SendCourseInvitationsCommand`):

| Field | Type | Rules |
|-------|------|-------|
| `CourseId` | `Guid` | Required |
| `StudentIds` | `Guid[]` | Optional; no empty GUIDs |
| `Emails` | `string[]` | Optional; each at most 320 characters before normalization |
| — | — | `StudentIds.Length + Emails.Length` between 1 and 50 (FR-013) |

**Output**: one `InvitationRecipientResult` per input row:

| Field | Type | Notes |
|-------|------|-------|
| `studentId` | `Guid?` | Set for rows from `StudentIds` |
| `email` | `string?` | Set for rows from `Emails`, as typed |
| `outcome` | `InvitationOutcome` | `invited`, `alreadyEnrolled`, `alreadyInvited`, `declined`, `invalidEmail`, `notAStudent` (FR-004) |
| `invitationId` | `Guid?` | Set when `invited` |
| `link` | `string?` | Set when `invited`: a path, `/catalog/{courseId}?invitation={token}` (research R1). The frontend adds its own origin |

The result also has the counts `invited` and `skipped`, and `remainingToday` (research R7).

### CourseInvitationListItem (owner list)

`invitationId`, `recipientKind` (`student` or `email`), `studentDisplayName?`, `email?` (only for
`email` rows), `status` (shown status, see Validity), `createdAt`, `respondedAt?`,
`invitedByDisplayName`.

Filter: `status` (one value, optional). Page size 1–100, default 20. Newest first.

### MyInvitation

`invitationId`, `courseId`, `courseTitle`, `teacherDisplayName`, `sentAt`. Only usable invitations
are listed (research R12).

### InvitationPreview (anonymous)

`courseId`, `courseTitle`, `teacherDisplayName`, `isUsable`, `kind` (`student` or `email`). No
recipient data (research R10).

### StudentOption (student search, research R9)

| Field | Type | Notes |
|-------|------|-------|
| `id` | `Guid` | |
| `displayName` | `string` | |
| `avatarUrl` | `string?` | Always `null` until 014 |

Query: `search` 3–256 characters after trimming, page at least 1, page size 1–50 (default 20).

## Constants (`Application/CourseInvitations/InvitationRules.cs`)

| Name | Value | Source |
|------|-------|--------|
| `MaxRecipientsPerRequest` | 50 | FR-013 |
| `MaxNewInvitationsPerCoursePerDay` | 200 | FR-013, research R7 |
| `MaxEmailLength` | 256 | matches Identity email length |
| `MinStudentSearchLength` | 3 | FR-014 |
| `MaxStudentSearchPageSize` | 50 | research R9 |
| `MaxMyInvitations` | 50 | research R12 |

## Frontend view models (`features/invitations/types.ts`)

They mirror the contract. The extra frontend-only model:

| Model | Fields | Rules |
|-------|--------|-------|
| `InviteFormValues` | `students: StudentOption[]`, `emailsText: string` | `parseEmailList(emailsText)` splits on newlines, commas, semicolons and spaces, trims, drops empties, and removes duplicates ignoring case. The total of students and parsed emails must be 1–50. The frontend only checks the format loosely; the server decides `invalidEmail` |
