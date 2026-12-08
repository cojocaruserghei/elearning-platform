# Research: Google Sign-In (023)

Each entry gives the decision, why, and what else was considered. Spec references: [spec.md](spec.md).

## R1. Flow: server-side authorization code with the official Google handler

- **Decision**: use the OAuth 2.0 authorization code flow, run by the API with
  `Microsoft.AspNetCore.Authentication.Google` 11.0.0 (Microsoft's own package, same version as the rest of
  ASP.NET Core 11). The browser goes to Google and back to the API with a full-page navigation; the SPA never
  sees a Google token.
- **Why**:
  - The handler already does the hard parts: the `state` value protected with Data Protection, a one-time
    correlation cookie, PKCE (on by default for Google), the code exchange with the client secret, and the
    user-info call.
  - Tokens stay on the server, and `SaveTokens = false` means none are kept (FR-011).
  - It fits the existing refresh cookie (R4), so after sign-in the session is the same as after a password
    sign-in (FR-008).
- **Alternatives rejected**:
  - *Google Identity Services in the browser (ID token posted to the API)*: needs Google's script on the page,
    adds an ID-token validation library or hand-written JWKS checks, and the One Tap / popup behaviour differs per
    browser.
  - *Hand-written OAuth client*: repeats what the handler does, with more room for `state` and PKCE mistakes.

## R2. Schemes: keep the bearer scheme the default, add an external cookie

- **Decision**:
  - Set `DefaultScheme = IdentityConstants.BearerScheme` explicitly in `AddAuthentication(...)`.
  - Add a cookie scheme `IdentityConstants.ExternalScheme` that holds the Google identity for a few minutes:
    cookie `ep_external`, `HttpOnly`, `Secure`, `SameSite=Lax`, path `/api/identity/google`, 5-minute lifetime,
    no sliding.
  - The Google scheme signs in to that cookie scheme (`SignInScheme = IdentityConstants.ExternalScheme`).
- **Why**:
  - Today `AddAuthentication()` names no default, and ASP.NET Core uses the only registered scheme as the
    default. Adding two more schemes would silently remove that default and break every `[Authorize]` endpoint
    and the hubs. Naming it keeps behaviour unchanged (SC-005).
  - `Lax` is needed because the return from Google is a cross-site navigation; `Strict` cookies set or read in
    that redirect chain are not sent.
- **Alternatives rejected**: `AddIdentityCookies()`, which also adds the application and two-factor cookie
  schemes the platform does not use.

## R3. Endpoints and redirects

All under `/api/identity/google/` so the existing proxy rules and the refresh cookie path (`/api/identity`) apply.
Details in [contracts/google-sign-in-api.md](contracts/google-sign-in-api.md).

1. `GET /api/identity/google/start?from=login|register&returnTo=&language=` validates its inputs, stores them
   in the authentication properties and challenges the Google scheme. Rate-limited with
   `IdentityRateLimiting.PolicyName`.
2. `GET /api/identity/google/callback` is the handler's `CallbackPath`, not a FastEndpoints class. It checks
   `state` and the correlation cookie, exchanges the code, writes `ep_external` and redirects to `complete`.
3. `GET /api/identity/google/complete` reads `ep_external`, deletes it whatever happens, sends
   `GoogleSignInCommand` through MediatR and:
   - on success, sets the refresh cookie with `RefreshTokenCookie.Issue` and redirects to
     `/auth/google/complete?returnTo=<path>`;
   - on failure, redirects to `/<from>?google=<code>` (R7).
   Rate-limited with the same policy.
4. The SPA page `/auth/google/complete` calls the existing `POST /api/identity/refresh`, which returns the access
   token, then navigates to `returnTo` (after `safeReturnTo`).

- **Why**: no token ever travels in a URL; the access token comes from the same refresh call the SPA already
  uses. Redirects are relative paths, so they work on any origin that serves both the SPA and `/api`.
- **Alternatives rejected**: putting the access token in the redirect URL fragment (leaks to history and
  extensions); a popup window with `postMessage` (blocked by popup blockers, harder to make accessible).

## R4. Origin: the SPA origin serves `/api`

- **Decision**: Google's redirect URI is `<SPA origin>/api/identity/google/callback`, for local development
  `http://localhost:5173/api/identity/google/callback`. Vite already proxies `/api` to the API without
  `changeOrigin`, so the API sees `Host: localhost:5173` and builds that URI itself. Behind a reverse proxy,
  `UseForwardedHeaders` (already on, with `X-Forwarded-Proto`) gives the right scheme.
- **Why**: the refresh cookie is `SameSite=Strict` with path `/api/identity`; it must be set on the SPA's own
  origin to be sent by the SPA's later refresh calls.
- **Note for the Platform agent**: a deployed host must forward `X-Forwarded-Host` too, or the API must be
  reached on the public host name. No change is needed for local development.

## R5. Account resolution (FR-002 to FR-007, BR-001 to BR-005)

`GoogleSignInCommandHandler` runs these steps in order. Google's stable id is the `sub` claim; the provider name
stored is `Google`.

1. The e-mail is not verified → `GoogleSignInError.EmailNotVerified` (FR-005). Nothing is read or written.
2. An account has the login (`Google`, `sub`):
   - deactivated → `AccountDeactivated` (FR-007);
   - otherwise sign in (FR-003, FR-006). Its platform e-mail address is not changed.
3. Otherwise, an account has the same e-mail address (normalized, as Identity compares):
   - deactivated → `AccountDeactivated` (FR-007, BR-002);
   - already has a Google login with another `sub` → `AlreadyConnected` (BR-004);
   - otherwise connect it and sign in (FR-004), and enqueue the warning e-mail (R6). Every role.
4. Otherwise, create a Student (BR-001) with no password, `EmailConfirmed = true`, the Google name as display name
   (the e-mail address if none), and the language from `start` (`en` if missing). Add the login and sign in
   (FR-002).
5. Then issue tokens with `IAuthTokenService.IssueAsync`, exactly as `LoginCommandHandler` and
   `RegisterCommandHandler` do.

- **Lockout**: the password lockout (5 attempts, 15 minutes) does not block Google sign-in. It counts wrong
  passwords; Google proves who the user is another way. Deactivation does block it. Rate limiting applies (R3).
  The spec's "Too many attempts" edge case records this.
- **Races**: two first sign-ins at once for the same person. The primary key (`LoginProvider`, `ProviderKey`) of
  `AspNetUserLogins` and the unique normalized e-mail stop a second account or a second connection. If the
  create or add fails with a duplicate, the handler runs steps 2 and 3 once more.
- **"One Google account per account"** is checked in code (step 3) because the table allows several providers per
  user. No unique index is added: there is one provider.
- **Alternatives rejected**: asking the user to confirm with their password before connecting (the user chose
  automatic connection in clarification 1); connecting by e-mail even when it is not verified (account takeover).

## R6. The warning e-mail (FR-013, BR-005, SC-006)

- **Decision**: new message `GoogleAccountConnectedEmail` in `Application/Identity/Emails/`, with Liquid templates
  `Infrastructure/Email/Templates/GoogleAccountConnected/{en,ro,ru}.{subject,html,txt}.liquid`. It names the
  account's e-mail address, the date and time (UTC, from `TimeProvider`), and says to contact an Admin if it was
  not them. It contains no link and no Google data.
- **Sent once**: it is enqueued only in step 3 of R5, which runs only while the account has no Google login.
- **Atomic, never blocking**: the handler enqueues to `IEmailOutbox` first and then adds the login. Identity's
  `AddLoginAsync` saves through the same `DbContext`, so the login and the outbox row commit together. Delivery
  is the outbox's job; a failed send is retried there and never touches the sign-in.
- **Alternatives rejected**: sending directly with MailKit in the request (slow, and a failure would either block
  sign-in or be lost).

## R7. Failure codes and messages (FR-009)

| Code in `?google=` | When |
|--------------------|------|
| `cancelled` | The user cancelled at Google, Google returned an error, `state` or the correlation cookie is missing or invalid, `complete` found no `ep_external` (expired, reused), or Google sent no e-mail address (spec US1 scenario 3) |
| `unverified` | Google says the e-mail is not verified |
| `deactivated` | The account is deactivated |
| `conflict` | The account is already connected to another Google account |
| `unavailable` | Google sign-in is not configured, or the code exchange or user-info call failed |
| `rate-limited` | The rate limit was hit on `start` or `complete` |

- The handler's `OnRemoteFailure` event redirects to `/<from>?google=cancelled` (or `unavailable` for a network
  or token-endpoint failure) and calls `HandleResponse()`, so no exception page is shown.
- `from` comes from the authentication properties; when they cannot be read (tampered `state`), it is `login`.
- `start` and `complete` are full-page navigations, so a JSON 429 would show as a raw page.
  `IdentityRateLimiting.WriteRejectionAsync` therefore redirects (302) to `/login?google=rate-limited` when the
  path starts with `/api/identity/google/`, and keeps the JSON problem response for every other path.
- The page shows the message in an alert and removes `google` from the address.

## R8. Configuration and secrets

- **Decision**: `Authentication:Google:ClientId` and `Authentication:Google:ClientSecret`, read from User Secrets
  in development and from environment variables elsewhere. Never in the repository (constitution, Principle V).
  `.env.example` gets two empty entries (Platform agent).
- When either value is missing, the Google scheme is not registered, `GET /api/identity/external-providers`
  returns no providers (the button is hidden, FR-001) and `start` redirects with `unavailable`.
- **Google Cloud setup** (documented in [quickstart.md](quickstart.md)): an OAuth client of type "Web
  application" with authorized redirect URI `http://localhost:5173/api/identity/google/callback`, scopes
  `openid`, `email`, `profile`.

## R9. Claims and the verified flag

- **Decision**: the handler's default user-info endpoint (`https://www.googleapis.com/oauth2/v3/userinfo`)
  returns `sub`, `email`, `email_verified`, `name`. The default claim actions map `sub`, `email` and `name`. Add
  `ClaimActions.MapJsonKey("email_verified", "email_verified")`. The value arrives as `True`/`true`; parse with
  `bool.TryParse`, and treat a missing or unparsable value as not verified.
- `Api` reads only these four claims from `ep_external` and passes them to the command. Nothing else from Google
  is kept: the picture and locale are ignored (picture is out of scope).

## R10. Showing the button only where Google works (FR-001, clarification 3)

- **Decision**: two checks, both needed.
  1. `GET /api/identity/external-providers` (anonymous) returns `{ "providers": ["Google"] }` when configured,
     else `{ "providers": [] }`. The SPA reads it with a TanStack Query hook, cached for the visit.
  2. The SPA hides the button when `window.location.hostname` is an IPv4 address or an IPv6 literal (in
     brackets). `localhost` and any host name with a letter in its last label pass.
- **Why**: Google refuses redirect URIs on bare IP addresses (other than `localhost`), so a button there could
  only fail. The LAN setup (`https://<LAN_IP>:8443`, `docs/local-network.md`) keeps e-mail and password.
- **Alternatives rejected**: deciding on the server from the `Host` header (the SPA already knows its own host,
  and the providers answer can then be cached without varying by host).

## R11. Logging (FR-011)

- Log one Information line per outcome: the outcome (`SignedIn`, `Created`, `Connected`) or the error code, and the
  platform user id when there is one. No e-mail address, name, `sub`, code, `state` or token.
- `OnRemoteFailure` logs the failure type, not the message (it can echo query values).

## R12. Course invitations and the rest of the session (FR-008, edge case "Course invitation")

- Invitations (008) are matched to the signed-in user's e-mail address when listed, so an account created with
  Google sees them like one created with a password. No change; covered by a quickstart scenario.
- Roles, refresh, sign-out and deactivation work unchanged, because the session is the same refresh token and
  access token pair.

## R13. Frontend button

- **Decision**: a `GoogleSignInButton` in `features/auth/components/`. It is a plain link styled per Google's
  branding rules for "Continue with Google" (the "G" logo as inline SVG, white background, the official text),
  pointing at `start` with `from`, `returnTo` and the current language.
- On press it sets a "working" state (spinner, `aria-busy`, `aria-disabled`, further clicks ignored) and lets the
  browser navigate. If the user comes back with the browser's Back button, the page resets the state on
  `pageshow`.
- **Why a link**: a full-page navigation to the API is what the flow needs; no `fetch`, so the AGENTS.md rule
  "all HTTP through `api-client`" is not affected.
