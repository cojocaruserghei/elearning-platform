# Data Model: Course Management UI

**Feature**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Date**: 2026-12-05

No new entities, tables or columns. Markdown is stored in the existing description columns. This
document lists the one new backend read model, the frontend view models, their validation rules, and the
rules that decide which actions are offered.

## Backend read model

### TeacherOption (new, `Application/Identity/DTO/TeacherOption.cs`)

| Field | Type | Rules |
|-------|------|-------|
| `Id` | `Guid` | The user's ID |
| `DisplayName` | `string` | Never empty; the email's local part when the user set none (005) |

Source: `IIdentityService.ListAsync` with `Role = "Teacher"` and `IsActive = true`. Email, roles and
lockout are not included (research R2).

### ListTeachersQuery (new)

| Field | Type | Rules |
|-------|------|-------|
| `Search` | `string?` | Optional; trimmed; at most 256 characters (`IdentityRules.MaxSearchLength`, as `GET /api/users`); matches display name or email, ignoring case |
| `PageNumber` | `int` | At least 1; default 1 |
| `PageSize` | `int` | 1–100; default 20 |

## Frontend view models

All fields mirror the existing API responses; see
[contracts/course-management-api.md](./contracts/course-management-api.md).

### CourseFormValues (`features/courses/types.ts`)

| Field | Type | Rules (FR-004) |
|-------|------|----------------|
| `title` | `string` | Required; 1–200 characters after trimming |
| `description` | `string` | Optional; at most 4000 characters of Markdown source, counted before trimming; sent as `null` when blank |
| `teacherId` | `string \| null` | Admin create only: required. Hidden and not sent for Teachers |

The character counter shows `length / limit` and turns red past the limit. The form blocks submit while
any rule fails.

### SessionFormValues (`features/course-sessions/types.ts`)

| Field | Type | Rules (003) |
|-------|------|-------------|
| `title` | `string` | Required; 1–200 characters after trimming |
| `description` | `string` | Optional; at most 4000 characters of Markdown source |
| `startsAtLocal` | `string` (`datetime-local`) | Required; must not be in the past (converted to UTC) |
| `endsAtLocal` | `string` (`datetime-local`) | Required; later than the start |

The form sends `startsAt` and `endsAt` as ISO 8601 UTC strings (FR-008, research R7). Editing details of
a planned session sends only `title` and `description`.

### ChangeReason (reschedule and cancel dialogs)

| Field | Type | Rules (003 FR-014) |
|-------|------|-------------------|
| `reason` | `string` | Required; 1–500 characters after trimming (`CourseSession.MaxChangeReasonLength`) |

### RosterEntry (`features/enrollments/types.ts`, from `CourseRosterEntryResponse`)

| Field | Type | Notes |
|-------|------|-------|
| `studentId` | `string` | |
| `displayName` | `string` | Shown with an initials avatar; the roster has no avatar image yet |
| `email` | `string \| null` | Present only for Admins (002 FR-009c) |
| `status` | `'Active' \| 'Withdrawn'` | The API has no Removed value. The badge shows Removed when `status = Withdrawn` and `isBlocked = true` (`rosterDisplayStatus`) |
| `enrolledAt` | `string` | Shown in local time |
| `withdrawnAt` | `string \| null` | Shown when set |
| `isBlocked` | `boolean` | True for a removed student who cannot enroll again; shows "Lift block" |

## Action rules

### Course actions (`getCourseActions`, research R14)

Input: course status, `canManage` (owner or Admin), `isAdmin`.

| Status | Offered when `canManage` | Admin only |
|--------|--------------------------|------------|
| Draft | Edit, Publish, Archive, Delete | — |
| Published | Edit, Unpublish, Archive | — |
| Archived | none (read-only) | Restore to Draft |

Every status change and Delete opens `ConfirmDialog` first (FR-006). Delete is never offered for
Published or Archived courses (FR-007).

### Course status transitions (from 001, unchanged)

```text
Draft ──publish──▶ Published ──unpublish──▶ Draft
  │                    │
  └──archive──▶ Archived ◀──archive──┘
                  │
                  └──restore (Admin)──▶ Draft
Draft ──delete (no sessions, enrollments or materials)──▶ (gone)
```

### Session actions (`getSessionActions`, research R13)

Input: session status, start and end, `now`, `canManage`.

| Status | Offered |
|--------|---------|
| Scheduled | Edit details, Reschedule, Cancel; Start when `startsAt − 15 min ≤ now ≤ endsAt` |
| Live | Complete |
| Completed, Cancelled | none |

No session action is offered when the course is Archived.

### Roster actions

| Entry | Offered |
|-------|---------|
| `status = Active` | Remove (confirm) |
| `isBlocked = true` | Lift block (confirm) |
| otherwise | none |

No roster action is offered when the course is Archived.

### Management tabs (research R1)

| Tab | Shown to |
|-----|----------|
| Details | owner, Admin |
| Sessions | owner, Admin |
| Students | owner, Admin |
| Invitations | not built (008 has no backend); will be owner only |
| Materials, FAQ | not built (012 has no backend) |
