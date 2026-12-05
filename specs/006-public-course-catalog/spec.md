# Feature Specification: Public Course Catalog

**Feature Branch**: `006-public-course-catalog` (not created yet)

**Created**: 2026-12-04

**Status**: Implemented

**Input**: Flow modeling, 2026-12-04: "As unregistered user you're able to check courses that are planned
for future, you can see it details and who is the teacher. If you want to apply it will ask you to
login/register and you can enroll in that course."

**Depends on**:
- [001-course-management](../001-course-management/spec.md): only Published courses are listed.
- [002-enrollments](../002-enrollments/spec.md): the enroll step at the end of the flow.
- [003-course-sessions](../003-course-sessions/spec.md): the next session date and the public schedule.
- [005-identity-users](../005-identity-users/spec.md): registration, login and the teacher's display name.

**Used by**: [008-course-invitations](../008-course-invitations/spec.md) (invitation links land on the
catalog page).

## Clarifications

### Session 2026-12-04

- Q: Which courses can a guest see? → A: Published courses only. No new "announced" status.
- Q: What makes a course "planned for the future"? → A: The start time of its first upcoming session. Courses have no dates of their own.
- Q: How much of the teacher does a guest see? → A: The display name only, for now. Never the email or ID.
- Q: Does registering log the user in? → A: Yes. Register returns the same result as login and the user continues straight to the enroll step.
- Q: Can a guest see the session schedule? → A: Yes, read-only, without any way to join.
- Q: Is a Published course with no upcoming session shown? → A: Yes, without a date. *(Default accepted during flow modeling.)*
- Q: How is the catalog sorted? → A: By next session start, soonest first. Undated courses come last. *(Default accepted.)*
- Q: Does the public schedule show session descriptions? → A: No. Title, start, end and status only. *(Default accepted.)*

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Browse the catalog as a guest (Priority: P1)

A visitor who isn't logged in opens the catalog and sees the Published courses, each with its teacher's
display name and the date of its next session.

**Why this priority**: This is how new students discover courses. Without it the platform can only be
used by people who already have an account and know a course exists.

**Independent Test**: Without a token, call `GET /api/catalog/courses`. The response lists Published
courses only, sorted by next session date, with undated courses last.

**Acceptance Scenarios**:

1. **Given** no login, **When** a guest opens `/catalog`, **Then** they see Published courses with title, a short description, teacher display name and next session date.
2. **Given** Draft and Archived courses, **When** the catalog is listed, **Then** they never appear.
3. **Given** a Published course with no Scheduled session in the future, **When** listed, **Then** it appears after all dated courses, with "No sessions planned yet".
4. **Given** more courses than one page, **When** the guest pages, **Then** paging works as in 001 (page ≥ 1, size 1–100).
5. **Given** a logged-in user, **When** they open `/catalog`, **Then** they see the same list, with their own enroll state per course (User Story 3).

---

### User Story 2 - View a course and its schedule as a guest (Priority: P1)

A guest opens one course to read its full description and see its planned sessions.

**Why this priority**: People decide whether to sign up from this page.

**Independent Test**: Without a token, call `GET /api/catalog/courses/{id}` for a Published course. The
response includes the full description and the Scheduled and Live sessions, without descriptions.

**Acceptance Scenarios**:

1. **Given** a Published course, **When** a guest opens `/catalog/{id}`, **Then** they see title, the Markdown description rendered safely, teacher display name and the schedule.
2. **Given** the schedule, **Then** it lists Scheduled and Live sessions only, each with title, start, end and status, in browser local time. Completed and Cancelled sessions are hidden.
3. **Given** a Draft or Archived course, or an unknown ID, **When** a guest opens it, **Then** 404 (the same answer for all three).
4. **Given** a Live session, **Then** the public page shows it as "Live now" but offers no Join action. Joining needs an Active enrollment (004).

---

### User Story 3 - Sign up or log in, then enroll (Priority: P1)

A guest presses Enroll, is sent to log in or register, and comes back to the same course to finish
enrolling.

**Why this priority**: It turns a visitor into a student without losing their place.

**Independent Test**: As a guest, press Enroll on `/catalog/{id}`, register a new account, and confirm
you land back on `/catalog/{id}` logged in, with the Enroll button active.

**Acceptance Scenarios**:

1. **Given** a guest, **When** they press "Log in to enroll", **Then** they go to `/login?returnTo=/catalog/{id}`, with a link to `/register` that keeps `returnTo`.
2. **Given** a successful registration, **Then** the user is logged in at once (005 FR-001a) and sent to `returnTo`.
3. **Given** a successful login, **Then** the user is sent to `returnTo`.
4. **Given** `returnTo` points outside the app (another origin or a protocol-relative URL), **Then** it is ignored and the user goes to `/`.
5. **Given** a logged-in Student back on the course page, **When** they press Enroll and confirm, **Then** 002's enroll step runs and the page shows "Enrolled", with the recording notice from 002 FR-001a.
6. **Given** a Student who is already enrolled, removed (002 FR-006c) or a Teacher or Admin, **Then** the button shows "Already enrolled", "You were removed from this course", or is hidden.

### Edge Cases

- A course is unpublished while a guest is looking at it: the next request returns 404 and the page says the course is no longer available.
- The first upcoming session is cancelled: the next session date moves to the next Scheduled one, or the course becomes undated.
- A session is Live: it doesn't count as "next session" for the date, but it does appear in the schedule as "Live now".
- Very long descriptions: the list shows a plain-text excerpt (first 300 characters, Markdown removed); the details page shows the whole text.
- A bot pages through the catalog fast: the per-IP rate limit returns 429 with `Retry-After`.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The catalog MUST be readable without authentication and MUST include only Published courses.
- **FR-002**: Each catalog item MUST include course ID, title, a plain-text description excerpt, `teacherDisplayName`, `nextSessionStartsAt` (nullable) and the count of Scheduled sessions in the future.
- **FR-003**: `nextSessionStartsAt` MUST be the earliest `startsAt` of the course's Scheduled sessions that start after the current time (`TimeProvider`).
- **FR-004**: The list MUST be sorted by `nextSessionStartsAt` ascending, then by title; courses with no next session MUST come last.
- **FR-005**: Course details MUST include the full Markdown description and the public schedule: Scheduled and Live sessions with ID, title, `startsAt`, `endsAt` and status. Session descriptions and live classroom IDs MUST NOT be exposed.
- **FR-006**: Details of a course that isn't Published MUST return 404, the same as an unknown ID.
- **FR-007**: The catalog MUST NOT expose teacher emails, teacher IDs, enrollment counts or any student data.
- **FR-008**: Catalog endpoints MUST allow at most 60 requests per minute per client IP; extra requests get 429 with `Retry-After`.
- **FR-009**: Login and register pages MUST accept a `returnTo` parameter and redirect there after success, only when it is a same-origin relative path starting with a single `/`.
- **FR-010**: Registration MUST log the user in (005 FR-001a), so the flow needs no second login.
- **FR-011**: The enroll button MUST reflect the user's state: guest, can enroll, already enrolled, removed, or staff (hidden).

### Key Entities

- No new entities. The catalog is a read model over **Course** (001), **CourseSession** (003) and **ApplicationUser.DisplayName** (005, read through `IUserProfileRepository`).

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Guest | Ownership rule |
|--------|-------|---------|---------|-------|----------------|
| List the catalog | ✅ | ✅ | ✅ | ✅ | Published courses only |
| View a catalog course | ✅ | ✅ | ✅ | ✅ | Published courses only |
| Enroll from the catalog | ❌ | ❌ | ✅ | ❌ (log in first) | 002 rules apply |

## Business Rules & State Transitions

- **BR-001**: The catalog never changes data. Enrolling uses 002's existing command.
- **BR-002**: Visibility follows course status only: Published → visible, anything else → 404.

## API Surface

| Operation | Who | Outcome on success | Failure outcomes |
|-----------|-----|--------------------|------------------|
| `GET /api/catalog/courses?page&pageSize` | Anyone | 200, paged list sorted per FR-004 | 400 invalid paging, 429 |
| `GET /api/catalog/courses/{id}` | Anyone | 200, details with public schedule | 404 not Published or unknown, 429 |
| `POST /api/identity/register` (changed, 005) | Anyone | Logs the user in, same result as login | 400, 429 |

The catalog endpoints are separate from `/api/courses` and have their own response types, so the
role-filtered course endpoints keep their current rules.

## Data & Migrations

- **New or changed data**: no new tables or columns. Migration `AddCourseSessionCatalogIndex` replaces
  `IX_CourseSessions_CourseId` with `IX_CourseSessions_CourseId_Status_StartsAt` for the next-session lookup.
  Its `Down` restores the old index.
- **Existing data**: N/A.
- **Retention / deletion**: N/A.

## Frontend Experience

- **Screens / routes affected**:
  - `/catalog` and `/catalog/:id`, public, outside `ProtectedRoute`, in a guest layout without the app sidebar. Logged-in users see the same pages inside the normal layout.
  - `/register` (new, 005 T040) and `/login`, both handling `returnTo`.
  - A "Browse courses" link on the login page and in the app navigation.
- **Who sees it**: everyone.
- **Empty / loading / error states**: "No courses are open yet"; skeleton cards while loading; 404 page "This course isn't available"; a retry message on network errors; a 429 message.
- **Localization**: all labels, the enroll button states and the empty and error messages in en, ro and ru. Dates in browser local time with the time zone shown.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A guest can go from `/catalog` to an Active enrollment, including registration, in under 3 minutes and without re-entering the course address.
- **SC-002**: No catalog response contains an email, a user ID, a session description or a live classroom ID (checked by endpoint tests).
- **SC-003**: The catalog list responds in under 300 ms at the 95th percentile with 1,000 Published courses.
- **SC-004**: Draft and Archived courses return 404 in 100% of tests.

## Known Gaps

- **Rate limit behind a proxy**: the `CatalogPerIp` limit keys on the connection's remote IP. Behind a
  reverse proxy without forwarded-headers handling, all guests share one bucket (inherited from 005 Known Gap 16).
- **No frontend tests**: the catalog pages, `safeReturnTo` and the enroll button have no automated
  frontend tests, because the frontend has no test runner yet.
- **Not run yet**: quickstart §3–§6 end to end (T062, including the SC-001 timing) and the §7
  performance check (T063, SC-003).
- **Old token flow in the frontend**: registration stores only the access token, the same as login,
  until the frontend moves to 005's refresh-cookie flow.

## Assumptions

- Search and category filters are out of scope for this version.
- Teacher profile pages (bio, avatar) are not shown in the catalog for now; see [014-user-profiles](../014-user-profiles/spec.md).
- Response caching is a plan decision; data must be no more than 60 seconds stale if caching is used.
- The FAQ and course materials are not public ([012-course-materials](../012-course-materials/spec.md)).
