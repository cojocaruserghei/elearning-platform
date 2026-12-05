# Data Model: Public Course Catalog

**Feature**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Date**: 2026-12-05

This feature adds no entities and no columns. The catalog is a read model over existing data. This file
defines:
- the read-model records the Application layer returns
- the rules for every field
- the one schema change, an index

## Sources (unchanged)

| Source | Owner | Fields read |
|--------|-------|-------------|
| `Course` | 001 | `Id`, `Title` (≤ 200), `Description` (Markdown, ≤ 4000, nullable), `TeacherId`, `Status` |
| `CourseSession` | 003 | `Id`, `CourseId`, `Title` (≤ 200), `StartsAt`, `EndsAt`, `Status` |
| `ApplicationUser` | 005 | `DisplayName` (≤ 256), looked up by `Course.TeacherId` |

`CourseSession.Description`, `Course.TeacherId`, user emails and any enrollment data are read by no catalog
query. `TeacherId` is used only for the join.

## Read models (`Application/Catalog/DTO/`)

### CatalogCourseSummary

One item of the catalog list (FR-002).

| Field | Type | Rules |
|-------|------|-------|
| `Id` | `Guid` | `Course.Id`. Always present. |
| `Title` | `string` | `Course.Title`, as stored. Never empty. |
| `Excerpt` | `string?` | Plain text made from `Course.Description` by `MarkdownExcerpt.From` (research R5): Markdown and HTML removed, whitespace collapsed, at most 300 characters. If it was cut, it ends with `…`, still within the 300. Null when the description is null or empty after stripping. |
| `TeacherDisplayName` | `string` | `ApplicationUser.DisplayName` of `Course.TeacherId`. Never the email or the ID (FR-007). |
| `NextSessionStartsAt` | `DateTimeOffset?` | The earliest `StartsAt` of the course's sessions with `Status = Scheduled` and `StartsAt > now`, where `now` comes from `TimeProvider` (FR-003). Null when there is none. Live sessions never count. |
| `UpcomingSessionCount` | `int` | The number of sessions that match the same filter as `NextSessionStartsAt`. `≥ 0`; 0 exactly when `NextSessionStartsAt` is null. |

### CatalogCoursePage

The paged list result.

| Field | Type | Rules |
|-------|------|-------|
| `Items` | `IReadOnlyList<CatalogCourseSummary>` | Ordered by `NextSessionStartsAt` ascending with nulls last, then `Title`, then `Id` (FR-004, research R3). |
| `TotalCount` | `int` | The number of Published courses. |
| `PageNumber` | `int` | Echoes the query. |
| `PageSize` | `int` | Echoes the query. |
| `TotalPages` | `int` (computed) | `ceil(TotalCount / PageSize)`, as in `GetCoursesResult`. |

### CatalogCourseDetails

One Published course (FR-005).

| Field | Type | Rules |
|-------|------|-------|
| `Id` | `Guid` | `Course.Id`. |
| `Title` | `string` | `Course.Title`. |
| `Description` | `string?` | The full Markdown source of `Course.Description`, unchanged. The client renders it without raw HTML (001 FR-018). |
| `TeacherDisplayName` | `string` | As in `CatalogCourseSummary.TeacherDisplayName`. |
| `NextSessionStartsAt` | `DateTimeOffset?` | As in `CatalogCourseSummary.NextSessionStartsAt`. |
| `Sessions` | `IReadOnlyList<CatalogSession>` | The public schedule. Only sessions with `Status` `Scheduled` or `Live`, ordered by `StartsAt` and then `Id`. A Scheduled session whose `StartsAt` has passed but that hasn't been started yet is still listed: it is still planned. |

### CatalogSession

One row of the public schedule (FR-005).

| Field | Type | Rules |
|-------|------|-------|
| `Id` | `Guid` | `CourseSession.Id`. |
| `Title` | `string` | `CourseSession.Title`. |
| `StartsAt` | `DateTimeOffset` | UTC. The client shows it in browser local time. |
| `EndsAt` | `DateTimeOffset` | UTC. Always after `StartsAt` (003 invariant). |
| `Status` | `CourseSessionStatus` | Only `Scheduled` or `Live`. Sent over the API as the enum name. |

Not included, on purpose: `CourseSession.Description`, `LastChangeReason`, any live classroom ID, and
any join link (FR-005, US2 scenario 4).

## Query inputs

### GetCatalogCoursesQuery

| Field | Type | Rules |
|-------|------|-------|
| `PageNumber` | `int` | Default 1; must be `≥ 1`. Otherwise 400 through `ValidationBehavior`. |
| `PageSize` | `int` | Default 20; must be in `1..100` (same as 001). Otherwise 400. |

### GetCatalogCourseQuery

| Field | Type | Rules |
|-------|------|-------|
| `CourseId` | `Guid` | From the route `{id:guid}`. An unknown ID or a course that isn't Published gives `GetCatalogCourseError.NotFound` (FR-006, BR-002). |

## Errors

| Enum | Values | HTTP |
|------|--------|------|
| `GetCatalogCourseError` | `NotFound` | 404 |

The list query has no error enum: it always succeeds, possibly with an empty page.

## State and visibility

The catalog changes no data (BR-001). Visibility depends only on `Course.Status`:

| `Course.Status` | In list | Details |
|-----------------|---------|---------|
| `Draft` | no | 404 |
| `Published` | yes | 200 |
| `Archived` | no | 404 |

Session status decides two things:

| `CourseSession.Status` | Counts as next session | In public schedule |
|------------------------|------------------------|--------------------|
| `Scheduled`, `StartsAt > now` | yes | yes |
| `Scheduled`, `StartsAt ≤ now` | no | yes |
| `Live` | no | yes ("Live now") |
| `Completed` | no | no |
| `Cancelled` | no | no |

## Schema change

| Table | Change | Migration |
|-------|--------|-----------|
| `CourseSessions` | Add the index `IX_CourseSessions_CourseId_Status_StartsAt` on (`CourseId`, `Status`, `StartsAt`). Drop `IX_CourseSessions_CourseId`, because the new index covers it. | `AddCourseSessionCatalogIndex` (research R4) |

No data migration is needed. The change is index-only and can be rolled back with the migration's `Down`.

## Contract addition outside the catalog

| Type | Change | Why |
|------|--------|-----|
| `Api/Endpoints/Enrollments/DTO/EnrollmentResponse` | Add `IsBlocked` (`bool`), taken from `Enrollment.IsBlocked`. | The enroll button must tell "removed" from "withdrew" (FR-011, research R9). |
