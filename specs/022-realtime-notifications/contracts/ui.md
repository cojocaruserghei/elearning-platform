# Contract: Notification UI (022)

Frontend-only. Paths are under `frontend/education-platform-web/src/`.

## NotificationsRealtimeProvider (`features/notifications/realtime/NotificationsRealtimeProvider.tsx`)

- Mounted once in `components/layout/AppLayout.tsx`, so it exists only on signed-in pages and stops when the user
  signs out.
- Opens the hub (contracts/notifications-hub.md) with automatic reconnect: 0, 2, 5, 10 and 30 seconds, then
  every 30 seconds. Before each connect, it awaits one authenticated unread-count request through `api-client`
  (research R5).
- On `NotificationReceived` or `NotificationUpdated`:
  1. invalidate `notificationsQueryKeys.all`;
  2. for `SessionStarted`, also invalidate the live-now query;
  3. pass the message to the announcer (`NotificationToasts` subscribes through `useNotificationMessages`).
- On `NotificationsRead`: invalidate `notificationsQueryKeys.all`.
- On reconnect: invalidate, then announce unread items from page 1 that are under 60 seconds old and not yet
  announced in this tab.
- Never shows a connection error. `useUnreadCount` keeps its 60-second poll (FR-005).

## Announcer (`features/notifications/realtime/announce.ts`)

A message is announced only if **all** of these hold:

- it is unread;
- its type is not `DailyDigest`;
- its id was not announced in this tab.

| Effect | Condition |
|--------|-----------|
| Toast | The tab is visible **and** this tab is not showing a classroom or the watch page. |
| Sound | The sound is on (`edu-notification-sound`) **and** no classroom is open in this browser **and** the sound gate allows it (once per id across tabs, at most once in 2 s, research R8). |

## NotificationToasts (`features/notifications/components/NotificationToasts.tsx`)

- **Region**: `role="region"` with an accessible name ("Notifications"). Inside it, a polite live region
  announces each new toast's title. Focus is never moved there.
- **Placement**: bottom-left from `sm` up; full width at the bottom below `sm`, above the existing success
  toasts. It never covers the page's main actions.
- **Stack**: at most 3 toasts, newest on top.
- **Each toast**:
  - the type icon (same map as `NotificationItem`);
  - the title (one line, shortened, full text in `title`);
  - the body (one line, shortened), from `describeNotification`;
  - for `SessionStarted`: a **Join** button with the accessible name "Join {session}";
  - a close button named "Close notification".
- **Timing**: closes 5 seconds after it appears. The timer pauses on `pointerenter` and `focusin` and restarts
  from 5 seconds on `pointerleave` and `focusout` (when focus leaves the toast).
- **Clicks**:
  - Clicking the toast body calls `useOpenNotification` (mark read and navigate) and closes the toast.
  - Join marks the notification read, goes to `/classrooms/{classroomId}` and closes the toast.
  - Close only closes it; the notification stays unread.
- **Keyboard**: the toast's body, Join and Close are reachable with Tab, all with visible focus rings. Escape
  closes the toast that has focus.

## Sound (`features/notifications/realtime/notification-sound.ts`)

- A Web Audio chime of about 300 ms at low volume.
- One `AudioContext`, unlocked on the first `pointerdown` or `keydown` anywhere.
- If the context is suspended, the sound is skipped silently.

## Sound switch (in `NotificationBell`'s dropdown)

- A button labelled "Notification sound", with `aria-checked`. It sits in the bell's `role="menu"`, so its role is
  `menuitemcheckbox`, the menu's equivalent of a switch.
- Reads and writes `edu-notification-sound` and follows other tabs through the `storage` event.

## Join in the list (`NotificationItem`, `SessionStarted` only)

- While `payload.sessionId` is in `useLiveNow().data.live`, a **Join** link to `/classrooms/{classroomId}`. It
  marks the notification read and is a separate control from the item's own button, never nested inside it.
- Once live-now has loaded and the session is not in it: the text "You can no longer join this session", with
  no Join (the session ended or the enrollment did; spec FR-014).
- While live-now is loading or failed: neither (the item works as today).

## Classroom presence (`features/classroom/`)

While joined, the classroom page and the watch page write `edu-classroom-open = Date.now()` every 5 seconds, and
remove it on unmount.

## Translations (en, ro, ru)

New keys under `notifications.realtime`:

- `region` ("Notifications")
- `join` ("Join"), `joinSession` ("Join {{title}}")
- `close` ("Close notification")
- `cannotJoin` ("You can no longer join this session")
- `sound` ("Notification sound")
- `generic` ("You have a new notification")

Toast titles and bodies reuse the existing `notifications.*` texts.
