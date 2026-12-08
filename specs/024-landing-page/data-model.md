# Data Model: Landing Page (024)

No new tables, columns, entities or migrations. The landing page only reads data that the public catalog (006)
already exposes.

## Read model: catalog course item (existing)

Source: `GET /api/catalog/courses` (006 FR-002, 019, 020), mirrored in
`frontend/education-platform-web/src/features/catalog/types.ts` as `CatalogCourseItem`.

| Field | Type | Used on the landing page |
|-------|------|--------------------------|
| `id` | GUID | the card's link to `/catalog/{id}` |
| `title` | string | card title |
| `excerpt` | string or null | short description (plain text, first 300 characters), clamped to 3 lines; null shows "No description yet." |
| `teacherDisplayName` | string | teacher line |
| `nextSessionStartsAt` | ISO date-time or null | next session date in browser local time; null shows "No sessions planned yet" |
| `upcomingSessionCount` | integer | "N upcoming sessions" under the date, as on the catalog card |
| `coverUrl` | string or null | card cover; null shows the standard placeholder |

Request used: `page=1`, `pageSize=6`, no `search`, no `sort` (default order: next session soonest, then title;
undated courses last).

Constraints relied on, all enforced by the existing API: Published courses only (006 FR-001, BR-002); no e-mail,
user id or student count (006 FR-007); 60 requests per minute per IP (006 FR-008).

## Front-end state

| State | Where | Notes |
|-------|-------|-------|
| Signed in or not | `tokenStorage.getAccessToken()` | decides landing page vs dashboard at `/` (research R1) |
| Language | i18next | picked in the `GuestLayout` header; carried into sign-up as today |
| Search text | local component state | up to 200 characters (`CATALOG_SEARCH_MAX_LENGTH`); submitted as `/catalog?search=…` (020 format) |
| Course list | TanStack Query, key `catalogQueryKeys.list({ page: 1, pageSize: 6 })` | shared cache with the catalog page for the same parameters |

## Navigation targets

| From | Action | Goes to |
|------|--------|---------|
| Landing page | "Sign up" (header), "Create a free account" (headline, closing call) | `/register?returnTo=%2Fcatalog`, then `/catalog` after sign-up (password or Google) |
| Landing page | "Log in" (header) | `/login`, then `/` (dashboard) after sign-in |
| Landing page | "Browse all courses" | `/catalog` |
| Landing page | a course card | `/catalog/{id}` (006 enroll flow) |
| Landing page | search submitted | `/catalog?search=<text>` or `/catalog` when empty |
| Any page | sign out | `/` (landing page) |
