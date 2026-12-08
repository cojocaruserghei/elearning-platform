# Research: Real-Time Notifications (022)

All Technical Context unknowns are resolved below. Each entry: Decision, Rationale, Alternatives considered.

## R1. How notifications reach the browser

- **Decision**: A new SignalR hub, `NotificationsHub`, at `/hubs/notifications`. It is `[Authorize]` for the
  three roles and has no client-callable methods: the server only sends. Messages go to
  `Clients.User(userId)`, so every open connection of that user receives them, on any API instance through the
  existing Redis backplane.
- **Rationale**: SignalR, its Redis backplane, the `access_token` query-string auth and the
  `@microsoft/signalr` client are already in the app (017 classroom). `Clients.User` gives per-user delivery
  for free, which is exactly FR-015.
- **Alternatives considered**:
  - Reuse `ClassroomHub`: its route is per classroom and it lives only while a class is open; notifications
    must reach every signed-in page. Rejected.
  - Server-Sent Events: a second realtime mechanism, and `EventSource` cannot send the bearer header. Rejected.
  - Faster polling (every few seconds): misses the 3-second target unless very frequent, and multiplies load by
    the number of open tabs. Rejected; the existing 60-second poll stays only as a fallback (R5).

## R2. When the server pushes: only after the notification is saved

- **Decision**: A new EF Core interceptor, `NotificationPushInterceptor` (Infrastructure/Notifications),
  modelled on `PendingJobsInterceptor`. In `SavingChanges` it collects tracked `Notification` entries that are
  `Added` (new) or `Modified` with a changed `PayloadJson` (a combined notification, 011 FR-008). After the save
  commits (right away without an explicit transaction, otherwise on `TransactionCommitted`) it hands them to a
  new Application interface, `INotificationRealtime`; on a failed save or a rollback it drops them. The Api
  layer implements the interface as `SignalRNotificationRealtime` with `IHubContext<NotificationsHub>`, as
  `SignalRClassroomNotifier` does for the classroom.
- **Rationale**: Notifications are created on many paths (course content, session changes, session start,
  recordings webhook, invitations, jobs), all through `INotificationPublisher` adding to the caller's unit of
  work. One after-commit hook covers every path, present and future, and never announces a notification that
  was rolled back. The codebase already uses exactly this pattern for background jobs.
- **Push failures**: a failed send is logged as a warning with the notification ids only (never the payload)
  and swallowed. The save has already succeeded, and the client catches up on its next poll or reconnect.
- **Alternatives considered**:
  - Push from each handler after `SaveChangesAsync`: many call sites, easy to forget. Rejected.
  - Domain events: the codebase has none; adding them is a larger change than this feature. Rejected.
  - Push inside `NotificationPublisher.PublishAsync`: it runs before the save, so a rollback would still
    announce. Rejected.

## R3. Keeping the unread count in step across tabs and devices

- **Decision**: After a successful save, `MarkNotificationReadCommandHandler` and
  `MarkAllNotificationsReadCommandHandler` call `INotificationRealtime.ReadStateChangedAsync(userId)`, which
  sends `NotificationsRead` to the user. The client refreshes its count and lists.
- **Rationale**: "Mark all read" uses `ExecuteUpdateAsync`, which bypasses the change tracker, so the
  interceptor cannot see it. Two explicit calls are simple and testable.
- **Alternatives considered**: send the new unread count in the message (the handler would need an extra
  query, and the client refreshes anyway); a browser-only `BroadcastChannel` (does not reach other devices).
  Both rejected.

## R4. Client: one connection per tab, cache-first

- **Decision**: A `NotificationsRealtimeProvider` in `AppLayout` (signed-in pages only) opens one hub
  connection per tab. When a notification arrives it:
  - invalidates the `notifications` queries (count and lists), so the bell and an open list update from the
    server, newest first, without duplicates (FR-002, FR-003);
  - also invalidates `live-now` for `SessionStarted`, so Join is offered (R11);
  - announces it with a toast and sound (R6–R10).

  The provider unmounts when the user signs out (navigation to `/login` leaves `AppLayout`), which stops the
  connection (FR-015).
- **Rationale**: Refetching keeps the server as the only source of truth. It reuses the existing hooks and
  paging, and it makes reconnect catch-up the same code path.
- **Alternatives considered**: insert the pushed item into the cached pages by hand. That is fiddly with paging
  and `keepPreviousData`, and it risks duplicates. Rejected.

## R5. Reconnects, expired access tokens and the fallback

- **Decision**:
  - Automatic reconnect with delays of 0, 2, 5, 10 and 30 seconds, then every 30 seconds while the tab is
    open.
  - Before every (re)connect, the hub's `accessTokenFactory` first makes one authenticated request through
    `api-client` (the unread count). That request refreshes an expired access token on a 401, as all API calls
    do, and then the stored token is returned. Its result also brings the count up to date (FR-004).
  - On `onreconnected`, invalidate the notification queries and announce any unread notification created in
    the last 60 seconds that this tab has not announced yet (R12).
  - `useUnreadCount` keeps its 60-second poll and refetch on focus (FR-005).
  - The `/hubs/classrooms` token middleware in `Program.cs` is widened to also cover `/hubs/notifications`.
- **Rationale**: Access tokens are opaque Identity tokens, so the browser cannot read their expiry. Only
  `api-client` knows how to refresh, through the HttpOnly cookie. Going through it once per connect reuses that
  logic without exporting it.
- **Alternatives considered**: export `refreshAccessToken` and refresh on every connect (refreshes needlessly);
  `CloseOnAuthenticationExpiration` on the server (closes healthy connections every hour). Both rejected.

## R6. The notification toast

- **Decision**: A new `NotificationToasts` component, separate from the existing `ToastProvider`, which is for
  plain success messages and closes on any click.
  - **Position**: bottom-left on screens `sm` and wider, so it never overlaps the success toasts at
    bottom-right; full width at the bottom on narrow screens, above the success toasts.
  - **Content**: the type's icon, then the title and body from the existing `describeNotification`, shortened
    to one line each with the full text in `title`. "session started" toasts also have Join.
  - **Behaviour**: at most 3 toasts, newest on top. Each closes after 5 seconds. The timer pauses while the
    pointer is over the toast or focus is inside it, and starts again at 5 seconds when that ends.
  - **Controls**: the close button closes the toast and leaves the notification unread. Clicking the toast
    runs `useOpenNotification`.
  - **Accessibility**: a polite live region; no focus is moved into it.
- **Rationale**: The request's toast is interactive (Join, open, close) and must pause for accessibility
  (WCAG 2.2.1). The success toast has none of that. A separate component leaves the existing
  `showToast` callers (21 files) untouched.
- **Alternatives considered**: extend `ToastProvider` with actions and pausing. It would change every existing
  toast's behaviour. Rejected.

## R7. The sound

- **Decision**: A short two-note chime (about 300 ms, quiet), synthesised with the Web Audio API. There is no
  audio file. A single `AudioContext` is created on the first user gesture and resumed then. If the context is
  still suspended (autoplay rules), the sound is skipped silently.
- **Rationale**: No asset to license, ship or cache. It handles browser autoplay rules without errors (spec edge
  case).
- **Alternatives considered**: an MP3 or OGG asset with `HTMLAudioElement`. It needs a licensed file and
  `play()` rejects under autoplay rules. Rejected.

## R8. One sound across tabs, at most once in 2 seconds

- **Decision**: Every tab that receives a notification asks for the Web Lock `edu-notification-sound`. Inside
  the lock it reads a small `localStorage` record `{ lastPlayedAt, recentIds }`. It plays only when the id is
  not in `recentIds`, at least 2 seconds have passed since `lastPlayedAt`, and no classroom is open (R9). Then
  it updates the record. Browsers without Web Locks play only from the visible tab.
- **Rationale**: The lock makes the check-and-set atomic across tabs, so exactly one tab plays (FR-010,
  SC-004). It also works when every tab is in the background.
- **Alternatives considered**: `BroadcastChannel` leader election (more moving parts); `localStorage` without a
  lock (two tabs can both see "not played"). Rejected.

## R9. Nothing while a classroom is open

- **Decision**: While a user has joined a classroom (`/classrooms/:id`, or the `/live-classes/:id/watch`
  viewer), that page writes `edu-classroom-open = <timestamp>` to `localStorage` every 5 seconds and removes it
  on leaving. A classroom counts as open while the stamp is under 12 seconds old.
  - The tab showing a classroom shows no toast.
  - No tab plays a sound while any classroom is open.
  - Counts still update.
- **Rationale**: Clarification 3 (no toast and no sound in the classroom). The heartbeat survives a crashed tab
  by expiring on its own.
- **Alternatives considered**: a check on the route only. It cannot stop another tab's sound from reaching the
  microphone. Rejected.

## R10. Which tab shows the toast

- **Decision**: Only a tab whose `document.visibilityState` is `visible` shows toasts. Hidden tabs update their
  count silently and do not queue toasts for later. The sound follows R8, so it plays even when every tab is
  hidden.
- **Rationale**: Spec edge cases; clarification 1 rules out browser system notifications.

## R11. When the Join button is offered

- **Decision**:
  - **Toast**: a "session started" toast always shows Join, because the session has just started. Join goes to
    `/classrooms/{classroomId}` and marks the notification read. If the session ended or the enrollment is gone
    in the meantime, the existing classroom page explains this and offers the course (017), which satisfies
    FR-014 for the toast.
  - **List entry**: Join is shown while the notification's `sessionId` is in the `live` list of the existing
    `GET /api/me/live-now` (018, `useLiveNow`). That list contains only sessions the caller teaches or is
    actively enrolled in. Once that list has loaded and the session is not in it, the entry says "You can no
    longer join this session". The wording covers both an ended session and an ended enrollment, which the
    live-now list cannot tell apart (spec FR-014). The list is refreshed when a "session started" notification arrives and on its existing
    interval.
- **Rationale**: One existing query answers the question for every item at once, with enrollment already
  checked on the server. No new endpoint is needed.
- **Alternatives considered**: one course-sessions query per item (N requests); a new "session status" endpoint
  (duplicates live-now). Both rejected.

## R12. What gets announced

- **Decision**:
  - **Announced with toast and sound**: `NotificationReceived` and `NotificationUpdated` (a combined
    notification that is still unread), and catch-up items after a reconnect that are unread, were created in
    the last 60 seconds, and have not been announced in this tab.
  - **Never announced**: `DailyDigest` (a summary of things already announced; it still updates the count and list live), read notifications, and anything older than
    60 seconds.
  - Each tab remembers the ids it announced, so nothing is announced twice.
- **Rationale**: FR-012, the reconnect edge case, and no duplicates (SC-006).

## R13. The sound switch

- **Decision**: An on/off switch (`role="switch"`) in the bell's dropdown. It is stored in `localStorage` as
  `edu-notification-sound` (`on` by default) and kept in step across tabs with the `storage` event.
- **Rationale**: Clarification 2 (per device, in the bell's dropdown).

## R14. Testing

- **Backend (xUnit + Moq)**:
  - `NotificationPushInterceptor`, in `tests/EducationPlatform.IntegrationTests/Notifications/` against the
    existing `PostgresFixture` (as the jobs interceptor is tested there): pushes after a save; does not push on
    a failed save or a rollback; waits for the commit inside a transaction; pushes a combined payload change;
    ignores read changes. Integration hosts that build the API get a `NoOpNotificationRealtime`, like
    `NoOpClassroomNotifier`.
  - `SignalRNotificationRealtime`: sends to `Clients.User`.
  - The two mark-read handlers call `ReadStateChangedAsync` only on success.
  - `NotificationsHub` has the `Authorize` attribute.
  - The architecture tests stay green.
- **Frontend (Vitest + Testing Library)**:
  - The toast queue: 5-second close with fake timers, pause and resume, max 3, close vs open, Join.
  - The sound gate: once across two simulated tabs, the 2-second throttle, off switch, classroom open.
  - The provider: query invalidation, announcement rules and catch-up, with a fake hub.
- **Manual**: quickstart.md, with two browsers.
