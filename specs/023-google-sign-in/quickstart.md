# Quickstart: Google Sign-In (023)

Proves the feature end to end. Contracts: [google-sign-in-api.md](contracts/google-sign-in-api.md),
[ui.md](contracts/ui.md). Rules: [data-model.md](data-model.md), [research.md](research.md).

## Prerequisites

- Local services from `compose.yaml` (PostgreSQL, Redis, Mailpit), the API and the web app running, opened at
  `http://localhost:5173` (not `127.0.0.1`, which is a bare IP).
- A Google Cloud OAuth client of type **Web application**:
  - Authorized JavaScript origin: `http://localhost:5173`
  - Authorized redirect URI: `http://localhost:5173/api/identity/google/callback`
  - While the consent screen is in "Testing", add the Google accounts you will use as test users.
- The client id and secret in the API's User Secrets (never in a committed file):

```powershell
dotnet user-secrets set "Authentication:Google:ClientId" "<client id>" --project src/EducationPlatform.Api
```

```powershell
dotnet user-secrets set "Authentication:Google:ClientSecret" "<client secret>" --project src/EducationPlatform.Api
```

- Google accounts: **G1** whose address has no platform account; **G2** whose address matches an existing
  password account (Teacher is a good test); **G3** for the deactivated case. A private window per scenario keeps
  sign-ins apart.

## Automated checks

```powershell
dotnet format EducationPlatform.slnx --verify-no-changes
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj
```

From `frontend/education-platform-web`:

```powershell
npm run lint
npm run build
npm test
```

## Scenarios

### S1. Create an account (US1, FR-002, BR-001, SC-001)

1. Switch the app to Romanian, open `/register`, press "Continue with Google". The button shows its working state.
2. Choose G1 at Google. Within 30 seconds you are on the dashboard, signed in.
3. The profile shows G1's name and address, role Student, language Romanian. Mailpit has **no** e-mail for G1.
4. Sign out. On `/login`, signing in with G1's address and any password fails as a wrong password.

### S2. Sign in again (US2, FR-003, FR-006, FR-008, SC-002)

1. Open `/courses/<id>` signed out; you land on `/login?returnTo=…`. Press "Continue with Google" and pick G1.
   You return to that course page (at most 2 presses when already signed in to Google).
2. Wait over 15 minutes (or delete the access token from storage) and use the app: the session renews. Sign out
   works.

### S3. Connect an existing account (US3, FR-004, FR-010, FR-013, SC-003, SC-006)

1. With G2's matching password account (e.g. a Teacher), press "Continue with Google" on `/login` and pick G2.
   You are signed in to the existing account with its role; no second account exists (Admin's user list).
2. Mailpit has exactly one "Your account was connected to Google" e-mail to that address, in the account's
   language.
3. Sign out and sign in with Google again: no new e-mail. Sign in with the password: it still works.

### S4. Refusals (FR-005, FR-007, FR-009, BR-004, SC-004)

1. **Cancel**: press the button and cancel at Google's consent screen. You are back on the same page (`/login` or
   `/register`) with the "cancelled" message; reloading does not show it again. No account was created.
2. **Deactivated**: an Admin deactivates G3's matching account. Google sign-in with G3 shows the "deactivated"
   message; no account is created.
3. **Conflict**: in the database, change the `ProviderKey` of G2's `AspNetUserLogins` row to another value (to
   act as "another Google account"). Google sign-in with G2 shows the "conflict" message and changes nothing.
   Restore the row.
4. **Replay**: after a successful sign-in, open `/api/identity/google/complete` again in the same tab: you land on
   `/login?google=cancelled` and nobody is signed in by it.
5. **Rate limit**: press the button more than 10 times in a minute: the "too many attempts" message appears.

### S5. Where the button shows (FR-001, clarification 3)

1. Remove the User Secrets values and restart the API: neither page shows the button or the "or" divider; e-mail
   and password work. Put them back.
2. Open the app on the local-network address `https://<LAN_IP>:8443` (docs/local-network.md) or
   `http://127.0.0.1:5173`: no button.

### S6. Invitations, languages, accessibility and privacy (FR-011, FR-012, edge case "Course invitation")

1. A Teacher invites a new address to a course; sign up with Google using that address: the invitation is shown,
   as after a sign-up by password.
2. In English, Romanian and Russian: the button, its working state, the completion page and each message are
   translated.
3. Tab to the button: visible focus ring; Enter starts the flow. Lighthouse (Accessibility) on `/login` with a
   failure message: no failed checks.
4. Search the API log for the session: only outcome lines with a user id; no e-mail address, Google id, code,
   `state` or token. No Google token is in the database.
5. SC-005: the existing login and register tests pass unchanged (Automated checks).
