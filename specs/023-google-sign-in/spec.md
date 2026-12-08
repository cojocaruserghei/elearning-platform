# Feature Specification: Sign In with Google

**Feature Branch**: `023-google-sign-in`

**Created**: 2026-12-08

**Status**: Draft

**Input**: User description: "Application should allow user to register or login via google"

## Clarifications

### Session 2026-12-08

- Q: How should a Google account with the same e-mail address as an existing password account be connected?
  → A: Automatically, because Google has verified the e-mail address; no password is asked, for every role.
- Q: When an existing account gets connected to Google automatically, should the platform send an e-mail to that
  account's address to say so? → A: Yes, one e-mail when an account is first connected to Google, for every role.
- Q: Should Google sign-in also work on the local-network address (`https://<LAN_IP>:8443`), or only on
  `localhost`? → A: Only where it can work (`localhost` and real domain names); on a bare IP address the button is
  hidden.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Create an account with Google (Priority: P1)

A visitor without an account opens the sign-up or sign-in page and chooses "Continue with Google". They pick
their Google account and agree to share their name and e-mail address. They come back to the platform already
signed in, as a new Student, and never choose a password.

**Why this priority**: It removes the password step from sign-up, which is where most new visitors give up. On
its own it gives a complete new way in for new users.

**Independent Test**: With a Google account the platform has never seen, press "Continue with Google" on the
sign-up page. The user lands on the dashboard, signed in as a Student, and their name and e-mail address come
from the Google account.

**Acceptance Scenarios**:

1. **Given** a visitor whose Google e-mail address has no account, **When** they finish "Continue with Google",
   **Then** a Student account is created with that e-mail address and the Google name, and they are signed in.
2. **Given** the visitor chose a language before signing up, **When** the account is created, **Then** that
   language is saved as their preferred language, as with sign-up by password.
3. **Given** the visitor cancels on Google's page or refuses to share their e-mail address, **When** they come
   back, **Then** no account is created and the page says that Google sign-in was cancelled, with the normal
   sign-up form still available.

---

### User Story 2 - Sign in with Google (Priority: P1)

A user whose account is already connected to Google signs in with one press of "Continue with Google", with
no password.

**Why this priority**: Without it, an account made with Google could never be used again. It completes US1.

**Independent Test**: Sign out of an account created in US1, press "Continue with Google" on the sign-in page,
and land signed in on the same account, with the same courses and notifications.

**Acceptance Scenarios**:

1. **Given** an account connected to a Google account, **When** the user finishes "Continue with Google",
   **Then** they are signed into that account, with the same roles and data as before.
2. **Given** an account an Admin has deactivated, **When** its owner tries "Continue with Google", **Then**
   sign-in is refused with a translated message saying the account is deactivated, and no new account is
   created.
3. **Given** a signed-in user, **When** their session expires, **Then** it renews exactly as for a password
   sign-in, and signing out ends it the same way.

---

### User Story 3 - Use Google with an existing password account (Priority: P2)

A user who already has an account with a password (for example a Teacher created earlier, or a Student who
registered by e-mail) wants to use Google instead of typing their password.

**Why this priority**: Most current users already have password accounts. Without this, "Continue with Google"
would either fail for them or create a duplicate account.

**Independent Test**: With a password account whose e-mail address matches a Google account, use "Continue with
Google" and end up in the existing account (with its courses and role), never in a second one.

**Acceptance Scenarios**:

1. **Given** a password account and a Google account with the same e-mail address, **When** the user finishes
   "Continue with Google", **Then** the Google account is connected to the existing account automatically,
   because Google has verified the e-mail address, and they are signed into it with its courses and role; no
   second account is ever created.
2. **Given** an existing account was just connected to Google, **When** the sign-in finishes, **Then** one
   e-mail goes to the account's address saying it was connected to Google, and later Google sign-ins send none.
3. **Given** a password account connected to Google, **When** the user signs in with their password instead,
   **Then** that still works.

---

### Edge Cases

- **Unverified Google e-mail**: Google says the e-mail address is not verified. The platform refuses the sign-in
  and creates nothing, because the address cannot be trusted to match an account.
- **E-mail changed on Google's side**: the account stays connected to the same Google account (identified by
  Google's own stable id, not by the e-mail address). The platform's e-mail address does not change by itself.
- **Account already connected to another Google account**: if the matching account is already connected to a
  different Google account, the sign-in is refused with a message (BR-004), and nothing changes.
- **Two Google accounts**: an account can be connected to one Google account. A different Google account with
  another e-mail address leads to a different platform account (or a new one, per US1).
- **Course invitation**: someone invited to a course by e-mail (008) who signs up with Google using that same
  address sees the invitation, as after a sign-up by password.
- **Google unavailable or misconfigured**: the sign-in page shows that Google sign-in is not available right
  now; e-mail and password still work. If Google sign-in is not configured at all, the button is not shown.
- **Opened on a bare IP address**: when the app is opened on an address Google does not accept for sign-in, such
  as the local-network `https://<LAN_IP>:8443`, the button is not shown; e-mail and password still work.
- **Interrupted or replayed return**: an expired, tampered or reused return from Google signs nobody in and
  shows the "cancelled" message.
- **Name missing**: if Google sends no name, the display name is the e-mail address, as for sign-up by password
  without a name.
- **Too many attempts**: the existing per-address limit on sign-in requests (10 a minute) also applies to Google
  sign-in. The password lockout after 5 wrong passwords does not block Google sign-in, because it counts wrong
  passwords and Google proves the user's identity another way; a deactivated account is still refused.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The sign-in page and the sign-up page MUST offer "Continue with Google" beside the existing
  e-mail and password form, which stays unchanged. The button MUST be shown only when Google sign-in is
  configured and the page's address is one Google accepts (`localhost` or a domain name, never a bare IP
  address).
- **FR-002**: Finishing "Continue with Google" with a Google e-mail address that has no account MUST create a
  Student account (the same role as sign-up by password) with that e-mail address, the Google name as display
  name, no password, and the language the visitor had chosen, and MUST sign the user in.
- **FR-003**: Finishing "Continue with Google" with a Google account already connected to a platform account
  MUST sign the user into that account.
- **FR-004**: A verified Google e-mail address that matches an existing account not yet connected to Google
  MUST connect that Google account to the existing account automatically, with no password asked, and sign the
  user in. This applies to every role, Teacher and Admin included. It MUST never create a second account.
- **FR-005**: The platform MUST accept only Google accounts whose e-mail address Google reports as verified.
- **FR-006**: A connected account MUST be recognised by Google's stable account id, so a later change of the
  e-mail address at Google does not break or move it.
- **FR-007**: A deactivated account MUST NOT be signed in through Google, and Google sign-in MUST NOT create a
  new account for its e-mail address.
- **FR-008**: After Google sign-in, the user's session MUST behave exactly as after a password sign-in: the same
  roles and permissions, renewal, sign-out, and the same immediate effect of role changes or deactivation.
- **FR-009**: Cancelling, refusing to share the e-mail address, or any failure at Google MUST create nothing,
  sign nobody in, and bring the user back to the page they started from with a clear, translated message.
- **FR-010**: Users with a password MUST still be able to sign in with it after connecting Google.
- **FR-011**: The platform MUST NOT store Google's access or refresh tokens, and MUST NOT log them or the data
  Google returns beyond the account id and the outcome.
- **FR-012**: All new text MUST be available in English, Romanian and Russian.
- **FR-013**: When an existing account is first connected to Google (FR-004), the platform MUST send one e-mail
  to the account's address, in the user's preferred language. It says which account was connected and when, and
  what to do if it was not them (contact an Admin). Accounts created with Google (FR-002) get no such e-mail. A
  failure to send it MUST NOT stop the sign-in.

### Key Entities *(include if feature involves data)*

- **User account** (EXTENSION of ApplicationUser): can now have no password, when it was created with Google.
- **External sign-in connection** (NEW, per account): which provider (Google) and that provider's stable account
  id. One account has at most one Google connection, and one Google account belongs to at most one platform
  account.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Visitor | Ownership rule |
|--------|-------|---------|---------|---------|----------------|
| Create an account with Google | n/a | n/a | n/a | ✅ | Always creates a Student |
| Sign in with Google | ✅ | ✅ | ✅ | n/a | Only into the account connected to that Google account (or matched per FR-004) |
| Connect an existing account to Google | ✅ | ✅ | ✅ | n/a | Automatic on the first Google sign-in with the account's verified e-mail address (FR-004) |

Roles are never taken from Google. Teacher and Admin roles are still given only by an Admin.

## Business Rules & State Transitions

- **BR-001**: A new account created through Google is always a Student.
- **BR-002**: A deactivated account cannot sign in by any method, and its e-mail address cannot be used to make
  a new account through Google.
- **BR-003**: An account created with Google has no password; setting or resetting a password is out of scope
  for this feature.
- **BR-004**: Connecting is automatic and happens once: the first Google sign-in whose verified e-mail address
  matches an existing account connects them (FR-004). From then on the account is found by the Google account id
  (FR-006). An account already connected to a different Google account is not connected again; the sign-in is
  refused with a message.
- **BR-005**: Connecting an existing account sends the warning e-mail of FR-013 exactly once per account.

## API Surface

| Operation | Who | Outcome on success | Failure outcomes |
|-----------|-----|--------------------|------------------|
| Start Google sign-in | Visitor | The browser goes to Google's account picker | Google sign-in not configured |
| Finish Google sign-in | Visitor coming back from Google | Signed in: new Student, connected account, or matched existing account | Cancelled, unverified e-mail, deactivated account, invalid or expired return, too many attempts |

## Data & Migrations

- **New or changed data**: the Google connection of each account (provider and stable account id). Accounts made
  with Google have no password.
- **Existing data**: existing accounts are unchanged and have no Google connection until their owner connects one.
- **Retention / deletion**: a connection is removed together with its account. The warning e-mail goes through
  the existing outgoing e-mail queue and follows its retention.

## Frontend Experience

- **Screens / routes affected**: the sign-in page and the sign-up page; a return step that finishes the sign-in
  and goes to the dashboard (or the page the user first asked for).
- **Who sees it**: visitors who are not signed in, on `localhost` or a domain name (FR-001).
- **Empty / loading / error states**: while waiting for Google, the button shows that it is working and cannot be
  pressed twice. Cancelled, unverified e-mail, deactivated account and "Google is not available" each show a
  translated message on the sign-in or sign-up page.
- **Localization**: the button text, the working state and each message, in en, ro and ru. The button follows
  Google's branding rules for "Continue with Google".

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A new visitor can create an account and reach the dashboard with Google in under 30 seconds,
  without typing any text on the platform.
- **SC-002**: A returning user signs in with Google in at most 2 presses when already signed in to Google in
  the browser.
- **SC-003**: No duplicate accounts: in testing, every Google sign-in with an e-mail address that already has an
  account ends in that one account (0 duplicates in 20 tries across new, connected and password accounts).
- **SC-004**: 100% of failed or cancelled Google sign-ins leave no new account and show a translated message.
- **SC-005**: E-mail and password sign-in and sign-up work exactly as before (their existing tests all pass).
- **SC-006**: Every account connected to Google in testing receives exactly one warning e-mail, and accounts
  created with Google receive none.

## Assumptions

- Trusting Google's verified e-mail address to connect existing accounts (clarification 1) means whoever controls
  that Google e-mail can sign into the matching platform account, Teacher and Admin accounts included. This was
  accepted for simplicity.

- The platform is registered with Google, and its credentials are supplied by configuration per environment,
  never stored in the repository. Local development uses a Google test project.
- On the local-network setup (docs/local-network.md), which uses a bare IP address, Google sign-in is not
  offered; making it work there (a domain name for the LAN address) is out of scope.
- Only Google is added. Other providers (Microsoft, Facebook, Apple) are out of scope, but nothing should stop
  them being added the same way later.
- Removing the Google connection, adding a password to a Google-only account, and password reset are out of
  scope.
- The profile picture is not taken from Google; users keep the avatar feature from 014.
- Course invitations (008) are matched by e-mail address, so they work for Google sign-ups with the same address.
- Reuses the existing sign-in result: the same access token, refresh cookie, roles and the AuthenticatedUser
  policy.
