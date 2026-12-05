# Research: Notifications

**Feature**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Date**: 2026-12-05

Each decision lists what was chosen, why, and what else was considered. "Checklist" references point to
the reviewer-owned files in `checklists/`; this file answers them but doesn't change their markers.

## R1. One Application publisher, called by use cases before their save

**Decision**: `INotificationPublisher.PublishAsync(NotificationRequest, CancellationToken)` in
`Application/Notifications`. It is implemented in Application (`NotificationPublisher`), not
Infrastructure, because it holds the business rules: who is active, who wants email, combining
(R7). It uses only Application interfaces:
- `INotificationRepository.AddRange` adds the rows to the unit of work.
- `IRecipientDirectory` gives each recipient's email, name, language, active flag and email preference
  (R3).
- `IEmailOutbox` (009) queues the optional email in the same unit of work.
- `IUnsubscribeLinks` builds the signed links (R9).

The caller calls `PublishAsync` and then `IUnitOfWork.SaveChangesAsync`. If the save fails, neither the
notifications nor the emails exist (FR-004). Endpoints never call it.

**Rationale**: the same "stored in the caller's save" pattern as 009's outbox and 015's job scheduler,
so there's no second transaction and no lost notification. Keeping the rules in Application makes them
unit-testable with fakes.

**Alternatives considered**:
- Domain events dispatched by the `DbContext` on save: implicit, and the repository has no domain-event
  plumbing today. Rejected.
- Writing notifications in a background job after the save: a crash between save and job loses them,
  unless the job is itself in the outbox (015 already buffers jobs until commit, but the job would then
  need to re-read everything). More moving parts for no gain. Rejected.

## R2. `ISessionChangeNotifier` for 003, built on the publisher

**Decision**: 003 FR-015 names `ISessionChangeNotifier`. 011 provides it in
`Application/Notifications/Services/SessionChangeNotifier.cs`:
- `SessionScheduledAsync(course, session)`, `SessionRescheduledAsync(course, session, previousStartsAt,
  previousEndsAt, reason)`, `SessionCancelledAsync(course, session, reason)`.
- Recipients are the course's Active-enrollment students
  (`IEnrollmentRepository.GetActiveStudentIdsAsync(courseId)`, new). A removed student (Withdrawn) is
  not one, so they stop getting notifications at once (Edge Cases).
- The Create, Reschedule and Cancel handlers call it just before `SaveChangesAsync`.

The teacher who made the change isn't notified. An admin's change isn't sent to the course teacher
either (no type for it; listed as a Known Gap).

Archiving a course cancels its future sessions (001). That cascade is **not** notified in 011: it can
cancel many sessions at once, and one "course archived" notification would be the right shape, which
the spec doesn't define. Known Gap.

**Rationale**: 003 stays free of notification details, and 012 and 013 get the same shape
(`IMaterialNotifier`, `IRecordingNotifier`) when they're built.

## R3. Recipients come from one batch lookup

**Decision**: `IRecipientDirectory.GetAsync(IReadOnlyCollection<Guid> userIds)` returns, for each user
that exists **and is active**:
- `Email`, `DisplayName`
- `PreferredLanguage` (`null` until 014 adds the column; then `EmailLanguages.Normalize` gives
  en, ro or ru, FR-010)
- `EmailNotificationsEnabled` (from `NotificationPreferences`; no row means `true`)

It is one query: `AspNetUsers` left-joined to `NotificationPreferences`, filtered by `IsActive` and the
ID list. Inactive and unknown users are left out, so they get neither an in-app notification nor an
email (Edge Cases: "a deactivated user").

**Rationale**: a session change in a large course must not do one query per student. The directory is
the only place that reads Identity tables, so 014's language column lands in one spot.

**Alternatives considered**: `IIdentityService.FindByIdAsync` per user (N queries, and it doesn't know
about preferences). Rejected.

## R4. Payloads: typed records, IDs plus display text, rendered as text by the client

**Decision**:
- Each type has an Application payload record (`SessionChangedPayload`, `DailyDigestPayload`, ...),
  serialized camelCase into `Notification.PayloadJson` (`jsonb`).
- Payloads hold the target IDs (course, session) and the display data at the time of the event (course
  title, session title, times, reason). They never hold HTML, tokens or anyone's email address.
- Size: `PayloadJson` at most 8,000 characters. Free text is cut before it goes in: a description to
  280 characters, a reason to 500 (003's limit).
- The frontend renders the text from `type` + payload with i18next, as React text nodes, never as HTML
  (security checklist CHK005).

**Rationale**: stored display data keeps old notifications readable after the session is renamed or
deleted, and lets the client localize (spec "Localization": text is rendered from the payload on the
client).

## R5. Opening a notification re-checks access on the target page

**Decision**: a notification only links. The target page loads its data through the normal endpoints,
which already apply access rules (a removed student gets 404 or 403 and the page's "not found"
state). The notification list itself is filtered to the owner only. No extra access check is added to
the payload (security checklist CHK006).

Target per type (UX checklist CHK002):

| Type | Target |
|------|--------|
| `DailyDigest` | `/schedule` (010); the dashboard until 010 ships |
| `SessionScheduled`, `SessionRescheduled`, `SessionCancelled` | `/courses/{courseId}?tab=sessions` |
| `MaterialAdded`, `FaqUpdated`, `MaterialRejected` | `/courses/{courseId}?tab=materials` (012) |
| `RecordingAvailable` | `/courses/{courseId}?tab=sessions` (013 may add a recording route) |
| `InvitationReceived` | `/invitations` (008) |

## R6. The digest is a 015 recurring job running a use case

**Decision**:
- Recurring job `notifications.daily-digest`, cron `0 7 * * *` (UTC), in
  `Infrastructure/Notifications/DailyDigestJob.cs`. It sends `SendDailyDigestsCommand` through MediatR.
- The window is **[D 07:00, D+1 00:00) UTC**, where D is the UTC date of `TimeProvider.GetUtcNow()`
  when the job runs. A session starting exactly at 07:00 is in; one at 00:00 the next day is out
  (testing checklist CHK001, CHK006).
- Sessions: status Scheduled or Live, course not Archived.
- Recipients: the course teacher ("You teach today") and the course's Active-enrollment students
  ("Your sessions today"). One user can be in both lists; they get one digest. Admins get one only
  through those roles. A user with no sessions gets nothing.
- `IDailyDigestQuery.GetEntriesAsync(from, to)` (Infrastructure, one query) returns
  `(UserId, Role, SessionId, CourseId, CourseTitle, SessionTitle, StartsAt, EndsAt)` rows.
- For a run that happens late (the API was down at 07:00 and 015 runs the missed occurrence at start),
  D is still the run's date, so a run after midnight UTC sends the next day's digest. Accepted, and
  noted in the quickstart.

**At most one per user per day (FR-003, SC-002)**:
- Each digest notification has `DedupKey = "digest:{userId}:{yyyy-MM-dd}"`, with a unique filtered
  index.
- The handler first reads which keys for that day already exist and skips those users.
- It saves in chunks of 50 users: notifications plus their emails in one save. If a chunk hits the
  unique index (`UniqueConstraintViolationException` for `IX_Notifications_DedupKey`), the chunk is
  discarded (change tracker cleared) and retried one user at a time, skipping the duplicates. A
  user's email is queued only in the save that stores their notification.
- 015 already runs a recurring occurrence once across instances; the index makes that a guarantee even
  if two runs overlap (a manual trigger plus the schedule).

**Alternatives considered**:
- `INSERT ... ON CONFLICT DO NOTHING`: would need raw SQL and a second step to know which rows won
  before queueing emails. Rejected.
- Per-user time zones: the spec fixes UTC; there is no user time zone today. Times in the digest are
  labeled "UTC" (UX checklist CHK003, CHK007).

## R7. Combining `MaterialAdded` (FR-008): in-app here, email with 012

**Decision**:
- `NotificationRequest` has an optional `CombineKey` (for example `material:{courseId}`). The publisher
  looks for the recipient's **unread** notification of the same type and key created **within the
  last 5 minutes, measured from that notification's `CreatedAt`** (a fixed window from the first
  upload, testing checklist CHK003). If found, it increments `count` in the payload and keeps
  `CreatedAt`; otherwise it adds a new notification.
- The window is a constant, `NotificationPublisher.CombineWindow`, tested with a fake `TimeProvider`.
- Emails for combined types are **not** sent at publish time. 012 adds them with a delayed job scheduled
  for the end of the window, which reads the final count and queues one email per recipient. 011
  documents that hook (contracts/notification-publisher.md) and builds no material email, since 012
  has no code yet.

**Rationale**: the in-app part is generic and small. The email part needs 012's message type and
templates, and building it without a caller would ship untested templates.

## R8. Preferences: one row per user, created on first change

**Decision**: Domain entity `NotificationPreferences(UserId, EmailNotificationsEnabled, UpdatedAt)`,
primary key `UserId`, foreign key to the user with cascade delete.
- No row means enabled (spec "Existing data").
- `PUT /api/me/notification-preferences` and the unsubscribe endpoint both upsert.
- `UpdatedAt` records when the choice was made (privacy checklist CHK002).
- The publisher reads the preference when the notification is published. An email already queued in
  the outbox is still sent; "from the next queued email onward" (SC-003) holds.

## R9. Unsubscribe token: HMAC-SHA256, versioned keys, no expiry

**Decision**:
- Token = `base64url(version byte ‖ keyId byte ‖ userId 16 bytes)` + `.` + `base64url(HMAC-SHA256(key,
  "unsubscribe:" ‖ those 18 bytes))`. About 70 characters, URL-safe.
- Keys: `Notifications:Unsubscribe:Keys` is a list of `{ Id, Secret }` (secret at least 32 bytes,
  base64). The highest `Id` signs; every listed key verifies. Rotation is adding a key with a higher
  ID; dropping an old key invalidates links signed with it (security checklist CHK001).
- Secrets come from user secrets or the environment, never `appsettings*.json`. Development gets a
  fixed, clearly marked development key in `appsettings.Development.json` so local links work; startup
  outside Development refuses that key.
- Comparison uses `CryptographicOperations.FixedTimeEquals`.
- **No expiry**, as the spec says: the only thing a token does is turn optional emails off, which the
  user can undo in Settings. A leaked token can at worst stop someone's optional emails.

**Alternatives considered**: ASP.NET Data Protection (keys stored per deployment, rotation handled,
but tokens are longer and tied to the key ring's storage, which this project doesn't persist today).
Rejected for now; noted in Known Gaps as a possible later switch.

## R10. One-click unsubscribe without prefetch accidents

**Decision** (security checklist CHK002, CHK003):
- The `List-Unsubscribe` header points at the **API**:
  `{Notifications:ApiPublicBaseUrl}/api/notifications/unsubscribe?token=...`, with
  `List-Unsubscribe-Post: List-Unsubscribe=One-Click` (RFC 8058). Mail clients POST to it. The endpoint
  is POST only, so link scanners that GET it change nothing.
- The footer link in the email body points at the **frontend** page
  `{Email:PublicBaseUrl}/unsubscribe?token=...`. The page shows what will happen and a "Turn off email
  notifications" button that POSTs. It does not act on load, because scanners also run pages.
  This differs from US4 scenario 2's "when opened, emails are turned off"; see plan Complexity
  Tracking.
- After the POST the page confirms, and links to `/settings` ("log in to turn them back on").
- The endpoint is anonymous, rate-limited per IP (10 per minute, the 006 catalog limiter pattern), and
  answers:
  - 204 when the token verifies, whether or not the user still exists or was already unsubscribed
  - 400 with one generic problem ("This unsubscribe link isn't valid.") for any malformed, tampered or
    unknown-key token
  So a response never says whether a user exists.
- It accepts an empty body or the form body `List-Unsubscribe=One-Click`.

**009 change this needs**: 009's `EmailOptions` has one `UnsubscribeUrl` used for both the header and
the footer. 011 adds `EmailOptions.UnsubscribePageUrl` (footer; falls back to `UnsubscribeUrl`), a
nullable `OutgoingEmails.UnsubscribePageUrl` column (migration `AddUnsubscribePageUrl`), and passes it
to the layouts. Small, backward compatible.

## R11. Reading notifications: own rows only, 404 for anyone else's

**Decision**:
- Every query filters on `UserId = currentUser.UserId`. Marking another user's notification read gets
  404, the same as an unknown ID (security checklist CHK004).
- List: `page` ≥ 1, `pageSize` 1–50 (default 20), newest first (`CreatedAt DESC, Id DESC`).
- Unread count: `COUNT(*) WHERE UserId = @me AND ReadAt IS NULL`, served by the
  `(UserId, ReadAt, CreatedAt)` index. The client shows "99+" above 99.
- Mark one read is idempotent (204 again on a read one). Mark all read is one `ExecuteUpdate`.
- Opening the dropdown doesn't mark anything read; clicking an item or "Mark all as read" does (UX
  checklist CHK006).

## R12. Polling (FR-007)

**Decision**: TanStack Query on the unread count with `refetchInterval: 60_000`,
`refetchIntervalInBackground: false` (hidden tabs don't poll) and `refetchOnWindowFocus: true`. Errors
are retried quietly with no toast (spec: "silent retry"). The dropdown list loads when it opens; after
a mark-read the count and list queries are invalidated.

The unread-count endpoint is an authenticated, indexed `COUNT`. At 60-second polling, 1,000 open tabs
are about 17 requests per second.

## R13. Retention and erasure

**Decision**:
- Recurring job `notifications.cleanup`, cron `15 4 * * *`, deletes notifications with
  `CreatedAt` older than 180 days (FR-009), in batches of 5,000 with `ExecuteDelete`.
- Why 180 days when 009 keeps emails for 30 (privacy CHK003, security CHK007): the notification list
  is a history the user reads in the app; the email outbox is a delivery log. Payloads hold only what
  the user could already see in their courses.
- Erasure (privacy CHK004): `Notifications.UserId` and `NotificationPreferences.UserId` have foreign
  keys to `AspNetUsers` with cascade delete, so deleting an account removes both. The platform has no
  account deletion today (005 deactivates), so this is ready for it.
- Data export (privacy CHK005): there is no export feature. When one exists, it should include the
  user's notifications and preference. Known Gap.

## R14. Email templates 011 adds

**Decision**: four message types in `Application/Notifications/Emails/`, each with nine templates (009
contract, "Adding an email type"):
- `DailyDigestEmail(RecipientName, Date, Teaching[], Attending[])`, where each item is
  `DigestEmailItem(CourseTitle, SessionTitle, StartsAt, EndsAt)`. Times are shown as `HH:mm UTC`, with
  "UTC" written out.
- `SessionScheduledEmail`, `SessionRescheduledEmail`, `SessionCancelledEmail`, with course and
  session titles, times, a course link built from `Email:PublicBaseUrl`, and the description or
  reason.

All four are optional emails, so each carries the unsubscribe links (FR-006). The 009 template set
test's sample-model builder learns to build lists of records, for the digest.

Service messages that ignore the opt-out (privacy checklist CHK001): invitations (008), and 005's
account emails if they are ever added. Everything 011 sends is optional.

## R15. Frontend shape

**Decision** (Frontend agent, `features/notifications`):
- `api/notifications-api.ts`, `hooks/use-unread-count.ts`, `use-notifications.ts`,
  `use-notification-mutations.ts`, `use-notification-preferences.ts`.
- `components/NotificationBell.tsx` replaces the static bell in `AppHeader`: a button with
  `aria-label` "Notifications, 3 unread", a badge, and a dropdown (menu semantics, Escape closes, focus
  returns to the bell).
- `components/NotificationItem.tsx` renders one type: icon, localized text from the payload, relative
  time ("5 minutes ago") with the absolute time in a `title` and `<time dateTime>` (UX CHK005).
- `pages/NotificationsPage.tsx` (`/notifications`, paged, 20 per page).
- `pages/SettingsPage.tsx` replaces the `/settings` placeholder with a "Notifications" section holding
  the switch. 014 adds its profile sections to the same page later.
- `pages/UnsubscribePage.tsx` at `/unsubscribe`, outside the authenticated layout.
- Text for all nine types in en, ro and ru, including plural forms for "3 new materials" (UX CHK001).
- Accessibility follows the existing components (the 007 tabs and dialogs): keyboard use, visible
  focus, labels (UX CHK008).

## R16. Out of scope here, ready for later features

| Feature | What 011 provides | What that feature adds |
|---------|-------------------|------------------------|
| 008 invitations | `InvitationReceived` type, its frontend text and target | Calls the publisher with `SendEmail = false` (008 sends its own email regardless of the opt-out) |
| 012 materials | `MaterialAdded` (with `CombineKey`), `FaqUpdated`, `MaterialRejected` types and texts; in-app combining | Its notifier, its email types and templates, the delayed combined email (R7) |
| 013 recordings | `RecordingAvailable` type and text | Its notifier and email |
| 014 profiles | `IRecipientDirectory.PreferredLanguage` | The language column; the directory reads it |
