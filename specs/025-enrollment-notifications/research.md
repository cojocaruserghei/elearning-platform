# Research: Enrollment Notifications for Teachers (025)

All decisions reuse what 011 (notifications), 012 (the combined "material added" notification) and 022 (live
delivery) already built. No Technical Context item was left open.

## R1. Raise the notification from the enrollment use case, in the same save

- **Decision**: `EnrollStudentCommandHandler` (002/008) calls a new `IEnrollmentNotifier.StudentEnrolledAsync`
  just before each of its two `SaveChangesAsync` calls (enrolling again, and a new enrollment). The notifier
  calls `INotificationPublisher.PublishAsync`, which adds the notification to the same unit of work.
- **Rationale**: 011 FR-004 and spec BR-002: use cases raise notifications through the publisher, stored with
  the change. If the save fails (for example `DuplicateEnrollmentException`), nothing is stored or sent, which
  gives FR-007. The handler's failure paths return before these calls.
- **Alternatives considered**: a domain event handled after the save (no domain events exist in this codebase);
  raising it from the endpoint (forbidden by 011 FR-004).

## R2. A notifier service, like the course-content notifier

- **Decision**: `Application/Notifications/Interfaces/IEnrollmentNotifier.cs` and
  `Application/Notifications/Services/EnrollmentNotifier.cs`, shaped like `CourseContentNotifier`: it builds
  the payload, the combine key and the follow-up job, so the enroll handler gains one dependency and one call.
- **Rationale**: keeps notification details out of the Enrollments feature; the same pattern 012 used.
- **Alternatives considered**: building the `NotificationRequest` inside the handler (mixes two features).

## R3. New type and payload, no schema change

- **Decision**: `NotificationType.StudentEnrolled = 11`. Payload
  `StudentEnrolledPayload(CourseId, CourseTitle, Count, LatestStudentName, LatestViaInvitation)` implementing
  `ICombinablePayload`: counts add up, the latest name and invitation flag win. Combine key
  `student-enrolled:{courseId}`.
- **Rationale**: the type is stored as an integer and the payload as JSON (011), so no migration is needed.
  `MaterialAddedPayload` is the model for combining.
- **Alternatives considered**: a list of all names in the payload (grows without limit; the text only needs the
  latest name and the count).

## R4. Combining follows the existing publisher rule

- **Decision**: use the publisher's combining as it is: a new enrollment folds into the teacher's **unread**
  "student enrolled" notification for the same course created less than 5 minutes earlier; otherwise a new
  notification starts. A combined update is pushed live like a new one (`NotificationPushInterceptor` pushes
  modified unread notifications whose payload changed).
- **Rationale**: one rule for every combinable type. It meets the spec's intent; the only difference is the
  wording of FR-005: a notification the teacher already read is not reopened, a new unread one starts instead.
  FR-005 is reworded to say so.
- **Alternatives considered**: reopening a read notification (would need a new publisher behaviour shared by
  "material added").

## R5. The email is sent when the 5-minute window closes

- **Decision**: no email at publish time. `AfterCombineWindow` schedules `SendStudentEnrolledEmailJob` (new, in
  `Application/Notifications/Jobs/SendStudentEnrolledEmail/`) for the end of the window of each new
  notification. Its handler reads the final payload and, if the teacher is still active and has email
  notifications on, calls `INotificationPublisher.QueueEmail` with a `StudentEnrolledEmail`. Registered with
  `AddJob<...>(maxAttempts: 3)` next to the material job.
- **Rationale**: exactly 012 research R7: at most one email per combined notification (FR-006, SC-004), the
  preference checked at send time, the unsubscribe link added by `QueueEmail`.
- **Alternatives considered**: email per enrollment (rejected in Clarifications), a daily summary (rejected in
  Clarifications).

## R6. Email templates

- **Decision**: `Infrastructure/Email/Templates/StudentEnrolled/{en,ro,ru}.{subject,txt,html}.liquid`, modelled
  on `MaterialAdded`, with one wording for a single student, one for an accepted invitation, and one for
  several students, and a link to `{{ appUrl }}/courses/{{ courseId }}?tab=students`.
- **Rationale**: the renderer picks the template by `TemplateName` and the recipient's language (011 FR-010).
- **Alternatives considered**: none.

## R7. The student's name

- **Decision**: the handler already loads the student's account (`IIdentityService.FindByIdAsync`, used to
  find invitations); the notifier gets `UserAccount.DisplayName`, cut to the display-name limit, or an empty
  name when the account or its name is missing; the client then shows a translated "A student". The
  account's `Email` and `UserName` are never passed to the notifier (the user name is often the email).
- **Rationale**: FR-002 and SC-005. One lookup, already made.
- **Note**: a display name is whatever the user typed. Some local seeded accounts use their email address as
  their display name; that is test data, not something this feature shows on its own.

## R8. Frontend

- **Decision**: add `StudentEnrolled` to `features/notifications/types.ts` with its payload type; its text in
  `notification-text.ts` (three wordings, plural forms for the count); its target in `notification-target.ts`
  (`/courses/{id}?tab=students`); an icon in `notification-icons.ts`; and translation keys in en, ro and ru.
  The bell, list, page, toast and sound need no change (022).
- **Rationale**: every type is added the same way; unknown types already show a fallback, so old clients keep
  working.
- **Alternatives considered**: none.

## R9. Testing

- **Decision**: unit tests for the payload combining, the notifier (recipient is the course's teacher, combine
  key, no email at publish, follow-up job), the enroll handler (notifier called once on both success paths and
  never on failures), the email job handler (preference on and off, missing notification, deactivated
  teacher); Vitest for the text, plurals and target. Quickstart for the live and email checks with Mailpit.
- **Rationale**: Principle VI; follows the tests of 011 and 012.
