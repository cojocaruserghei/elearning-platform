# Research: Course Management UI

**Feature**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Date**: 2026-12-05

Each decision lists what was chosen, why, and what else was considered. The Technical Context had no
open "NEEDS CLARIFICATION" items once these were settled.

## R1. Which tabs ship now

**Decision**: The management page ships the **Details**, **Sessions** and **Students** tabs. The
**Invitations**, **Materials** and **FAQ** tabs are not rendered until 008 and 012 have a backend. The
tab list is built from a single table, so adding a tab later is a one-line change plus its component.

**Rationale**: 008 (course invitations) and 012 (course materials) are Draft specs with no plan, no
endpoints and no tables. A tab without an API would be dead UI. FR-005 already requires hiding tabs the
viewer may not use; a tab whose feature doesn't exist is treated the same way.

**Alternatives considered**:
- Placeholder tabs with "Coming soon": rejected, because they show actions that don't work and need
  translations that will be thrown away.
- Building 008 and 012 inside 007: rejected, because each has its own domain, migrations and rules.

## R2. Admin teacher picker endpoint (FR-010)

**Decision**: Add `GET /api/users/teachers?search&page&pageSize` (AdminOnly) as a new query
`Identity/UseCases/Queries/ListTeachers/`. The handler calls the existing
`IIdentityService.ListAsync(new UserListFilter(search, "Teacher", isActive: true, page, pageSize))` and
returns only `id` and `displayName`.

**Rationale**: The filtering, paging and search already exist for `GET /api/users`. A separate endpoint
keeps the response minimal: the picker needs no email, lockout or role data. It also leaves room to open
the endpoint to other roles later without exposing the admin user list.

**Alternatives considered**:
- Have the frontend call `GET /api/users?role=Teacher&status=active`: it works today, but returns admin
  fields the picker doesn't need, and the spec names the dedicated endpoint.
- A new repository method: not needed, because `ListAsync` covers the filter.

## R3. Translated error messages (SC-002)

**Decision**: A frontend `problem-messages.ts` maps an `ApiError` to a translation key using the action,
the HTTP status and the ProblemDetails `detail` (or `title`) text that the backend sends today. Each
action has a translated fallback for every status (400, 403, 404, 409, 429, 5xx), so an unknown detail
still shows a translated message. Raw server text and status codes are never shown.

The detail strings come from the existing endpoints, for example:
- `DeleteCourseEndpoint`: "Course has content; archive it instead." and "Only draft courses can be
  deleted."
- `ArchiveCourseEndpoint`: the `SessionLive` case ("End the live session first", US2 scenario 4).
- `CourseSessionConflicts`: archived, concurrent change, outside start window, overlap.
- `EnrollmentConflicts` and the remove/unblock endpoints.

**Rationale**: No backend change is needed, and the fallback guarantees SC-002 even if a detail changes.

**Alternatives considered**:
- Add a stable `code` extension to every ProblemDetails: cleaner, but it changes about 20 endpoints that
  this feature doesn't own. Recorded as a follow-up in the spec's Known Gaps.
- Show the server's English `detail`: fails SC-002 for ro and ru.

## R4. Markdown editing (FR-003)

**Decision**: A `MarkdownEditor` component: a `<textarea>` with Write and Preview tabs. Preview uses the
shared `MarkdownContent` from 006 (react-markdown, `skipHtml`, http/https/mailto links only). A counter
shows the Markdown source length against the limit.

**Rationale**: `MarkdownContent` already meets SC-003. A textarea keeps the source exact, so the counter
matches the API's 4000-character rule.

**Alternatives considered**: a WYSIWYG editor (TipTap, MDXEditor): rejected for size and because it
hides the source that the limit counts.

## R5. Toasts

**Decision**: A small in-house `ToastProvider` and `useToast()` in `src/components/ui/`. Toasts render in
a `role="status"` `aria-live="polite"` region, close after 5 seconds or on click, and stack at most three.

**Rationale**: Only success messages need toasts ("Course created", "Changes saved"). That is about 60
lines and needs no dependency.

**Alternatives considered**: `sonner` or `react-hot-toast`: they work, but a dependency for one message
type isn't justified.

## R6. Confirmations (FR-006)

**Decision**: A shared `ConfirmDialog` built on the native `<dialog>` element with `showModal()`. That
gives focus trapping, Escape to close and the `::backdrop` overlay without code. It takes a title, a
message, a confirm label and a `destructive` flag (red button). An optional child slot holds the reason
field for reschedule and cancel.

**Rationale**: Every status change and delete needs the same dialog; native `<dialog>` is accessible
and supported by all current browsers.

**Alternatives considered**: `window.confirm`: can't be translated in its buttons or styled, and can't
hold a reason field.

## R7. Local time and UTC (FR-008)

**Decision**: Session times are entered with `<input type="datetime-local">`. The value is converted with
`new Date(value).toISOString()` before sending, which applies the browser's time zone. Times are shown
with `Intl.DateTimeFormat` including the short time zone name. The formatting helpers move from
`features/catalog/format.ts` to `src/lib/date-time.ts` so the catalog and 007 share them.

**Rationale**: The browser already knows the user's zone; the API stores `DateTimeOffset` in UTC.

**Alternatives considered**: a date-picker library or `date-fns-tz`: not needed for one input type.

## R8. Unsaved changes

**Decision**: Forms report whether they are dirty. Switching tabs while a form is dirty opens
`ConfirmDialog` ("Discard your changes?"). A `beforeunload` listener covers closing or reloading the
page.

**Rationale**: The app uses `BrowserRouter`, not a data router, so React Router's `useBlocker` is not
available. The spec asks only about switching tabs.

**Alternatives considered**: moving to `createBrowserRouter` to get `useBlocker`: a larger change to
`main.tsx` and `App.tsx` than this feature needs. Recorded as a known gap for in-app navigation away
from a dirty form.

## R9. Routes and page split

**Decision**:
- `/courses/new` → `CreateCoursePage`, wrapped in `RoleProtectedRoute allowedRoles={['Admin','Teacher']}`.
- `/courses/:id` → `CoursePage`, which loads the course and the current user, then renders
  `CourseManagementView` for the owner or an Admin, and `CourseStudentView` for everyone else.
- The active tab is kept in `?tab=details|sessions|students`, so it survives reloads and can be linked.

**Rationale**: One URL per course, as the spec lists. The backend already decides who may read the
course; the page only decides which view to show.

**Alternatives considered**: separate `/courses/:id/manage` route: rejected because the spec names
`/courses/:id` for both views.

## R10. Ownership check in the UI (FR-005)

**Decision**: `canManage = roles.includes('Admin') || course.teacherId === currentUser.id`. The UI uses it
only to choose the view and hide actions. The backend stays the authority: a 403 from any management
call shows "You no longer own this course" and refetches the course (Edge Cases).

**Rationale**: `GET /api/courses/{id}` already returns `teacherId`, and `GET /api/users/me` returns `id`.

## R11. Frontend tests (SC-003)

**Decision**: Add **Vitest**, **@testing-library/react** and **jsdom** as dev dependencies, with
`npm run test`. Tests cover the logic that can break silently:
- `MarkdownContent`: `<script>`, `onerror`, `javascript:` links and raw HTML render as text (SC-003)
- `problem-messages.ts`: every mapped detail and each status fallback (SC-002)
- `date-time.ts`: local input to UTC and back
- the course form validation (FR-004)
- `getCourseActions` (status and role to the offered actions)

**Rationale**: SC-003 says "tested". Vitest reuses the Vite config and needs no extra build setup. The
constitution records the missing frontend test framework as a gap and says adding one is a deliberate
decision; this is that decision (Complexity Tracking).

**Alternatives considered**: Playwright end-to-end tests: valuable, but they need the API and database
running; left for later. Manual checks only: doesn't meet "tested".

## R12. Query keys and refresh (FR-001)

**Decision**:
- Course mutations invalidate `coursesQueryKeys.all` (list and detail) and the catalog keys, because a
  publish or archive changes the public catalog.
- Session mutations invalidate a new `courseSessionsQueryKeys.list(courseId)`.
- Roster mutations invalidate `enrollmentsQueryKeys.roster(courseId)`.
- Any 409 on a course command also refetches the course, so the page shows the current status (Edge
  Cases).

## R13. Session actions and the start window

**Decision**: The Sessions tab offers actions by status:
- Scheduled: Edit, Reschedule, Cancel, and Start when `now` is between 15 minutes before the start and
  the end (mirrors `CourseSession.StartWindowLead`).
- Live: Complete.
- Completed and Cancelled: none.

The server still decides; a 409 "outside its start window" is shown inline.

"Open classroom" is not built: the frontend has no classroom page, and `GET /api/courses/{id}/sessions`
does not return the live classroom ID. It is recorded as a known gap for 004's frontend.

## R14. Course actions by status

**Decision**: One pure function `getCourseActions(course, viewer)` returns the offered actions:

| Status | Owner | Admin |
|--------|-------|-------|
| Draft | Edit, Publish, Archive, Delete | same |
| Published | Edit, Unpublish, Archive | same |
| Archived | none (read-only) | Restore to Draft |

The course cards in `/courses` use the same function for the Delete action (US3).

## R15. Admin teacher picker UX

**Decision**: A searchable select in the create form, shown only to Admins. It searches
`/api/users/teachers` 300 ms after the last keystroke, with 20 results per page. It is required, and its
validation message says "Choose a teacher".

**Rationale**: The number of teachers is small, but search keeps it usable as it grows.
