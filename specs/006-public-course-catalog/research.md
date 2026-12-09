# Research: Public Course Catalog

**Feature**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Date**: 2026-12-05

Each section records one decision the spec left to the plan, or one question the existing code raised.

## R1. Where the catalog lives in the backend

- **Decision**: A new feature folder `Application/Catalog/` with two queries, `GetCatalogCourses` and
  `GetCatalogCourse`, and one read-only interface, `ICatalogReadRepository`. The handlers return
  read-model records from `Application/Catalog/DTO/`, not entities. Endpoints go in `Api/Endpoints/Catalog/`.
- **Rationale**: The spec keeps the catalog apart from `/api/courses`, so the role-filtered course rules
  don't change (spec "API Surface"). Returning entities, as `GetCoursesResult` does, would make it easy to
  leak `TeacherId` or session descriptions. A projection returns only the fields that may be public
  (FR-005, FR-007, SC-002).
- **Alternatives considered**:
  - Add an `anonymous` mode to `GetCoursesQuery` and `ICourseRepository.GetPageAsync`. Rejected: it mixes
    two visibility rules in one query and puts public and internal fields in one response type.
  - Reuse `ICourseRepository` and `ICourseSessionRepository` and build the result in the handler. Rejected:
    it loads whole entities and needs one query per course for the next session and the teacher name.

## R2. Getting the next session, the count and the teacher name in one query

- **Decision**: `CatalogReadRepository` (Infrastructure) builds one EF Core projection over `Courses`
  where `Status == Published`, with correlated subqueries on `CourseSessions` for:
  - `NextSessionStartsAt`: the smallest `StartsAt` of `Scheduled` sessions with `StartsAt > now`
  - `UpcomingSessionCount`: the count of the same sessions

  It joins `Users` on `TeacherId` for `DisplayName`. `now` comes from the handler's `TimeProvider` and is
  passed in as an argument (FR-003; Principle III).
- **Rationale**: One round trip for a page of up to 100 courses. Npgsql translates `Min` and `Count` on a
  filtered navigation into SQL subqueries.
- **About `IUserProfileRepository`**: the spec's Key Entities name it as the source of the display name.
  It answers one user at a time, so using it here would add one query per course. The catalog reads the
  same column (`ApplicationUser.DisplayName`) through a join in the Infrastructure layer instead. Layer
  rules don't change, because the join is in Infrastructure.
- **Alternatives considered**: Add `GetDisplayNamesAsync(IEnumerable<Guid>)` to `IUserProfileRepository`
  and call it once per page. That works too, but it takes two round trips and the details query would still
  need its own call. Keep it in mind if 014 (user profiles) moves display names out of `AspNetUsers`.

## R3. Sorting with undated courses last, and stable paging

- **Decision**: `ORDER BY (NextSessionStartsAt IS NULL), NextSessionStartsAt, Title, Id`. In EF:
  `OrderBy(c => c.Next == null).ThenBy(c => c.Next).ThenBy(c => c.Title).ThenBy(c => c.Id)`. Page with
  `Skip`/`Take` and get `TotalCount` with a separate `CountAsync` over the same filter, as
  `CourseRepository.GetPageAsync` already does.
- **Rationale**: It meets FR-004 on any database, without relying on PostgreSQL's `NULLS LAST` default.
  `Id` as the last key keeps pages stable when two courses have the same date and title.
- **Alternatives considered**: Keyset paging. Rejected for now: the spec asks for page and size paging
  "as in 001" (US1 scenario 4).

## R4. Index for the next-session lookup

- **Decision**: Add a composite index on `CourseSessions (CourseId, Status, StartsAt)` and drop the
  single-column `CourseId` index, because the composite one covers it (`CourseId` is its first column).
  This ships as the migration `AddCourseSessionCatalogIndex`.
- **Rationale**: The subqueries in R2 filter by course and status and then take the smallest `StartsAt`,
  which this index answers directly. The spec says "the plan decides" (Data & Migrations). EF Core does not
  add a separate index for the foreign key when another index starts with the foreign key column.
- **Alternatives considered**: Keep both indexes. Rejected: the old one becomes redundant and slows writes.
  A partial index `WHERE Status = 1`. Rejected: EF Core supports it (`HasFilter`), but the status filter
  is also used for Live sessions in the schedule, and the full composite index serves both.

## R5. Plain-text excerpt (300 characters, Markdown removed)

- **Decision**: A pure static helper, `Application/Catalog/MarkdownExcerpt.cs`, with
  `string? From(string? markdown, int maxLength = 300)`. It removes Markdown syntax with a few regular
  expressions:
  - code fences
  - image and link syntax (keeps the link text)
  - headings and strikethrough markers
  - list and quote markers
  - HTML tags

  Inline emphasis and code markers are kept (amended 2026-12-09) so the card can show bold and
  italics; the client renders them with react-markdown limited to `strong`, `em` and `code`, without
  raw HTML. It then collapses whitespace and cuts the text at 300 characters, moving the cut before an
  inline span rather than splitting it. If it had to cut, the last character
  is `…`, so the result is never longer than 300. The handler calls it on each item of the page.
- **Rationale**: It meets the edge case "first 300 characters, Markdown removed" with no new package. The
  output is plain text and the frontend shows it as text, so a missed construct can't inject markup; at
  worst a stray symbol remains. The whole description (at most 4000 characters, 001) is read for each item
  of a page, which is at most 100 × 4 KB.
- **Alternatives considered**:
  - Markdig's `Markdown.ToPlainText`. Rejected: it adds a NuGet package for one helper. Worth revisiting
    if the backend ever has to render Markdown.
  - Cut in SQL with `LEFT(Description, 600)` before stripping. Rejected: it isn't needed at this size, and
    cutting in the middle of a Markdown construct makes stripping less reliable.

## R6. Rate limit (FR-008: 60 per minute per IP)

- **Decision**: A second named policy, `CatalogPerIp`, with a fixed window of 60 requests per minute. It
  lives in a new `Api/Services/CatalogRateLimiting.cs` and is registered through
  `services.Configure<RateLimiterOptions>(...)`, so it joins the existing `AddRateLimiter` setup from
  `IdentityRateLimiting`. Both catalog endpoints share one partition per client IP (`catalog|{ip}`), so
  the limit counts list and details requests together. The 429 body and `Retry-After` come from the
  existing global `OnRejected` in `IdentityRateLimiting`.
- **Rationale**: The spec sets one budget for each client across the catalog. The identity limiter
  partitions by path, which suits login but would give a bot 60 list requests plus 60 details requests.
  Reusing `OnRejected` keeps one 429 format across the API.
- **Change to the shared 429 text**: the current detail text, "Too many attempts from this address", is
  worded for login. Change it to a neutral "Too many requests from this address. Wait and try again." The
  identity tests check the status, the header and the content type, not this text.
- **Known limit**: behind a reverse proxy, the IP is the proxy's address (005 Known Gap 16). This feature
  inherits that gap; forwarded headers are Platform work.
- **Alternatives considered**: A global limiter for every anonymous request. Rejected: it's broader than
  the spec asks for and would affect the health endpoint.

## R7. Caching

- **Decision**: No response caching in this version.
- **Rationale**: The spec allows caching only if data stays at most 60 seconds stale, and it doesn't
  require it. SC-003 (p95 under 300 ms with 1,000 Published courses) should be met by one indexed query per
  page (R2, R4); the quickstart measures it. Caching would also need to be cleared on publish, unpublish,
  session changes and teacher renames.
- **Revisit if**: the SC-003 measurement fails. In that case, use output caching with a 30-second expiry
  on the list endpoint. Stale results are then at most 30 seconds old, within the spec's limit.

## R8. Endpoint authorization for anonymous access

- **Decision**: Both catalog endpoints call `AllowAnonymous()` instead of a named policy.
- **Rationale**: FR-001 requires reading without a token. Principle IV lists only the three named policies,
  but `Login`, `Register`, `Refresh`, `Logout` and `HealthCheck` already use `AllowAnonymous()`. This is
  recorded in the plan's Complexity Tracking table.
- **Token handling**: when a valid bearer token is sent, the response is the same, because the catalog
  doesn't depend on the caller. An invalid or expired token must not turn a public read into a 401. With
  `AllowAnonymous()`, ASP.NET Core doesn't challenge for a missing or expired bearer token. The frontend
  still sends the token when it has one (R10).

## R9. Enroll button state (FR-011)

- **Decision**: The catalog API never reports enrollment state. The frontend works it out from data it can
  already get:
  - **Guest** (no session): show "Log in to enroll" and link to `/login?returnTo=/catalog/{id}`.
  - **Teacher or Admin** (no Student role): hide the button.
  - **Student**: call the existing `GET /api/courses/{id}/enrollments/me` (002):
    - 404: show "Enroll"
    - `Active`: show "Already enrolled"
    - `Withdrawn` with `isBlocked: true`: show "You were removed from this course"
    - `Withdrawn` with `isBlocked: false`: show "Enroll" (re-enroll, 002)
- **Contract change (Backend first)**: add `bool IsBlocked` to `Api/Endpoints/Enrollments/DTO/EnrollmentResponse.cs`
  from `Enrollment.IsBlocked`. The change is additive, so existing clients aren't affected. Without it, the
  page can't tell "removed" from "withdrew" (002 FR-006c).
- **Rationale**: The catalog responses stay the same for everyone, which keeps a later cache simple (R7) and
  means no personal data is ever in a catalog response (FR-007). The enroll step itself is 002's
  `POST /api/courses/{id}/enrollments`, unchanged (BR-001).
- **Alternatives considered**: An optional `myEnrollmentState` field on catalog details when a token is
  sent. Rejected: the response would then depend on the caller, which mixes public and personal data.

## R10. Frontend: public routes, guest layout and `returnTo`

- **Decision**:
  - In `App.tsx`, the routes `/catalog` and `/catalog/:id` sit outside `ProtectedRoute`. A small
    `CatalogLayoutSwitch` renders `GuestLayout` (header with logo, a language picker and "Log in"/"Sign up"
    links, no sidebar) for guests, and `AppLayout` for signed-in users.
  - `src/lib/return-to.ts` exports `safeReturnTo(value: string | null): string`. It returns the value only
    when it starts with a single `/` (not `//`, not `/\`) and has no scheme. Otherwise it returns `/`
    (FR-009, US3 scenario 4).
  - `LoginPage` and `RegisterPage` read `returnTo` from the query string and navigate to
    `safeReturnTo(...)` after success. The register and login links keep the parameter.
- **API client**: catalog calls go through `api-client.ts` like every other call. The client must not
  redirect to `/login` when a catalog call returns 401, because that can't happen on these routes after R8.
  The task should check the 401 path in `api-client.ts` (lines ~54 and ~122) and skip the
  refresh-and-redirect logic for requests without a stored token.
- **Dependency on 005 T040**: `/register` doesn't exist yet (005 T040, frontend). If T040 is not done when
  006 starts, 006 creates `RegisterPage` itself, with `returnTo` support, against the 005 contract
  (`specs/005-identity-users/contracts/identity-api.md`). Either way, 006 relies on the refresh cookie flow
  from that contract.

## R11. Rendering Markdown safely

- **Decision**: Add the npm package `react-markdown` and a shared component,
  `src/components/ui/MarkdownContent.tsx`. Raw HTML is never rendered: no `rehype-raw`, and `skipHtml` is
  set. Links get `rel="noopener noreferrer"` and only `http`, `https` and `mailto` URLs are allowed, via
  `urlTransform`.
- **Rationale**: 001 FR-018 and 007 FR-003 require a sanitizing renderer with no raw HTML on every page
  that shows a description. `react-markdown` builds React elements and never uses `dangerouslySetInnerHTML`,
  so it is safe by default. A shared component lets 007 reuse it.
- **Alternatives considered**:
  - `marked` plus `DOMPurify`. Rejected: two packages, and it goes through an HTML string.
  - Plain text with `white-space: pre-wrap`. Rejected: it doesn't meet 001 FR-018.

## R12. Testing approach

- **Decision**:
  - **Unit tests**: both handlers (success, `NotFound`), the list validator, `MarkdownExcerpt`, and both
    endpoints. Endpoint tests serialize the response and assert that no `email`, `teacherId`,
    `description` on sessions, `liveClassroomId` or GUID other than course and session IDs appears (SC-002).
  - **Integration tests (Testcontainers Postgres, existing `PostgresFixture`)**:
    - `CatalogReadRepository`: Published-only filter, the next session with Live, Completed, Cancelled and
      past sessions ignored, undated courses last, the tie-break order, paging totals, the teacher name,
      and the schedule containing only Scheduled and Live sessions.
    - The rate limit: the 61st request gives 429 with `Retry-After`, following `IdentityRateLimitingTests`.
  - **SC-003**: checked by the quickstart (seed 1,000 courses, time 100 list requests) instead of an
    automated timing test, because timings on shared test machines are unreliable.
  - **Frontend**: no test framework (constitution, Principle VI gap). `safeReturnTo` is checked by hand in
    the quickstart.
