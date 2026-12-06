# Contract: Changed User, Roster and Enrollment Responses

**Feature**: [../spec.md](../spec.md) | **Research**: [../research.md](../research.md)

All changes are additive: existing fields keep their names and meaning, so current clients keep working.

## `GET /api/users/me` (005)

Adds:

| Field | Type | Notes |
|-------|------|-------|
| `avatarUrl` | string or null | signed, 60 minutes (research R5) |
| `preferredLanguage` | `en`, `ro`, `ru` or null | the frontend applies it after sign-in (research R8) |

## `GET /api/users` and `GET /api/users/{id}` (005, AdminOnly)

`UserResponse` adds `avatarUrl` and `createdAt`. `displayName` is already returned (FR-009; 014 adds a
test that pins it). Query parameters are unchanged: `search` (part of email or display name, ignoring
case), `role`, `status` (`active`, `inactive`), `page`, `pageSize` (≤ 100).

## `GET /api/courses/{id}/enrollments` (002 roster, TeacherOrAdmin)

`CourseRosterEntryResponse` adds `avatarUrl`. `email` stays null for teachers (already the case; 014 adds
the SC-001 test).

## `GET /api/users/{id}/enrollments` and `GET /api/me/enrollments` (002)

`MyEnrollmentResponse` adds `isBlocked` (true after a staff removal until the block is lifted).

## `POST /api/identity/register` (005)

`RegisterRequest` adds an optional `preferredLanguage` (`en`, `ro`, `ru`); the registration page sends the
UI language (research R8). Other values are a 400 field error.

## `GET /api/students` (008 student search, TeacherOrAdmin)

Unchanged; it returns no email today. 014 adds the SC-001 test for it.
