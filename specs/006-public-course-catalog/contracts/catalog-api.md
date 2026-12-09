# Contract: Public Course Catalog API

**Feature**: [../spec.md](../spec.md) | **Data model**: [../data-model.md](../data-model.md) | **Date**: 2026-12-05

Backend owns this contract (AGENTS.md). Frontend mirrors it in
`frontend/education-platform-web/src/features/catalog/types.ts` and `api/catalog-api.ts`.

JSON uses camelCase. Times are ISO 8601 in UTC. Enums are sent as their names.

## Common to both catalog endpoints

- **Auth**: none. `AllowAnonymous()`. A bearer token may be sent and is ignored; the response is the same
  for every caller.
- **Rate limit**: 60 requests per minute per client IP, shared by both endpoints (policy `CatalogPerIp`).
  When exceeded:

  ```http
  HTTP/1.1 429 Too Many Requests
  Content-Type: application/problem+json
  Retry-After: 37

  { "status": 429, "title": "Too many requests.", "detail": "Too many requests from this address. Wait and try again." }
  ```

- **Never in a response**: emails, user IDs (including the teacher's), enrollment counts, student data,
  session descriptions, change reasons, live classroom IDs (FR-005, FR-007, SC-002).

## `GET /api/catalog/courses`

List Published courses.

**Query**

| Name | Type | Default | Rules |
|------|------|---------|-------|
| `page` | int | 1 | ≥ 1 |
| `pageSize` | int | 20 | 1–100 |

**200 OK**

```json
{
  "items": [
    {
      "id": "6f1c1d1e-5c1a-4c4e-9a3e-1f6f0b8a7c10",
      "title": "Intro to Algebra",
      "excerpt": "Learn equations step by step. We start with one variable and…",
      "teacherDisplayName": "Maria Popescu",
      "nextSessionStartsAt": "2026-12-10T16:00:00+00:00",
      "upcomingSessionCount": 6
    },
    {
      "id": "0b8e7b0a-2a51-4d36-8d53-2f0b9f5f1a22",
      "title": "Watercolor Basics",
      "excerpt": null,
      "teacherDisplayName": "Ion Rusu",
      "nextSessionStartsAt": null,
      "upcomingSessionCount": 0
    }
  ],
  "totalCount": 2,
  "pageNumber": 1,
  "pageSize": 20,
  "totalPages": 1
}
```

- Order: `nextSessionStartsAt` ascending, courses with `null` last, then `title`, then `id`.
- `excerpt`: one line of at most 300 characters. Block Markdown, links, images and HTML are removed;
  inline emphasis and code (`**strong**`, `*em*`, `_em_`, `` `code` ``) are kept and the client renders
  them, without raw HTML. A cut never splits one of those spans. `null` when there is no description.
- An empty catalog returns `items: []` and `totalCount: 0`.

**400 Bad Request**: `page < 1` or `pageSize` outside 1–100. This is the existing validation
`ProblemDetails` with `errors.pageNumber` / `errors.pageSize`.

**429**: see above.

## `GET /api/catalog/courses/{id:guid}`

One Published course with its public schedule.

**200 OK**

```json
{
  "id": "6f1c1d1e-5c1a-4c4e-9a3e-1f6f0b8a7c10",
  "title": "Intro to Algebra",
  "description": "## What you'll learn\n\n- Linear equations\n- Graphs",
  "teacherDisplayName": "Maria Popescu",
  "nextSessionStartsAt": "2026-12-10T16:00:00+00:00",
  "sessions": [
    {
      "id": "a0f4…",
      "title": "Week 1: Variables",
      "startsAt": "2026-12-05T16:00:00+00:00",
      "endsAt": "2026-12-05T17:30:00+00:00",
      "status": "Live"
    },
    {
      "id": "b7c2…",
      "title": "Week 2: Equations",
      "startsAt": "2026-12-10T16:00:00+00:00",
      "endsAt": "2026-12-10T17:30:00+00:00",
      "status": "Scheduled"
    }
  ]
}
```

- `description`: the full Markdown source, or `null`. Render it without raw HTML.
- `sessions`: only `Scheduled` and `Live` sessions, ordered by `startsAt`. It may be empty.
- `status` is `"Scheduled"` or `"Live"`. The response has no join information; joining a Live session
  needs an Active enrollment (004).

**404 Not Found**: the course doesn't exist, or it is Draft or Archived. The body is the same in all
three cases.

**429**: see above.

## Changed: `GET /api/courses/{id:guid}/enrollments/me` (002)

This is an additive change, used by the enroll button (FR-011).

```json
{
  "id": "…",
  "courseId": "…",
  "studentId": "…",
  "status": "Withdrawn",
  "enrolledAt": "2026-11-20T09:00:00+00:00",
  "withdrawnAt": "2026-11-28T12:00:00+00:00",
  "isBlocked": true
}
```

`isBlocked` is new. It is `true` when a teacher or admin removed the student and the block hasn't been
lifted (002 FR-006c). The same field is added to the `201` body of `POST /api/courses/{id}/enrollments`,
because both use `EnrollmentResponse`.

How the frontend picks the button:

| Caller | Response | Button |
|--------|----------|--------|
| Guest | – (not called) | "Log in to enroll" → `/login?returnTo=/catalog/{id}` |
| Teacher or Admin | – (not called) | hidden |
| Student | 404 | "Enroll" |
| Student | `status: "Active"` | "Already enrolled" |
| Student | `status: "Withdrawn"`, `isBlocked: true` | "You were removed from this course" (disabled) |
| Student | `status: "Withdrawn"`, `isBlocked: false` | "Enroll" |

## Unchanged, used by the flow

- `POST /api/courses/{id}/enrollments` (002): the enroll step. A Student who gets 409 here (for example,
  the course was unpublished in the meantime) sees the 002 error message.
- `POST /api/identity/register` and `POST /api/identity/login` (005,
  [identity-api.md](../../005-identity-users/contracts/identity-api.md)): registration logs the user in,
  so the client goes straight to `returnTo`.

## Frontend routes (UI contract)

| Route | Access | Layout |
|-------|--------|--------|
| `/catalog` | everyone | `GuestLayout` for guests, `AppLayout` when signed in |
| `/catalog/:id` | everyone | same |
| `/login?returnTo=…` | guests | existing login layout |
| `/register?returnTo=…` | guests | same as login |

`returnTo` is used only when it is a relative path that starts with exactly one `/` (not `//` or `/\`).
Anything else sends the user to `/` (FR-009).
