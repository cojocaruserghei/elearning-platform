# Contract: Google Sign-In API (023)

Backend owns this contract (AGENTS.md). The frontend mirrors the providers response in
`features/auth/types.ts` and `api/auth-api.ts`. Design: [research.md](../research.md) R3, R7, R10.

All paths are on the SPA's origin (`/api` is proxied to the API, research R4). Every endpoint here is anonymous.

## GET `/api/identity/external-providers`

Which external sign-in providers are configured.

- **Auth**: `AllowAnonymous`. Not rate-limited (static answer).
- **200** `application/json`:

```json
{ "providers": ["Google"] }
```

`providers` is empty when Google is not configured. Values are from a closed set: `Google`.

- **Caching**: the SPA caches the answer for the visit.

## GET `/api/identity/google/start`

Begins Google sign-in. Opened by a full-page navigation (a link), never by `fetch`.

| Query | Rule |
|-------|------|
| `from` | `login` or `register`; anything else is treated as `login`. The page failures return to. |
| `returnTo` | Optional local path where the user goes after sign-in. Kept only if it starts with `/` and not `//` or `/\`, has no control characters, and is at most 2048 characters; otherwise `/`. |
| `language` | Optional `en`, `ro` or `ru`; used only when an account is created. |

- **Auth**: `AllowAnonymous`; rate-limited with `IdentityRateLimiting.PolicyName`.
- **302** to Google's authorization endpoint (scopes `openid email profile`, PKCE, `state`), with
  `redirect_uri = <origin>/api/identity/google/callback`.
- **302** to `/<from>?google=unavailable` when Google is not configured.
- **302** to `/login?google=rate-limited` when rate-limited.

## GET `/api/identity/google/callback`

The Google handler's `CallbackPath`. Not a FastEndpoints class and not called by the SPA.

- Valid return: writes the `ep_external` cookie and **302** to `/api/identity/google/complete`.
- Cancelled at Google, Google error, missing or invalid `state` or correlation cookie: **302** to
  `/<from>?google=cancelled` (`from` = `login` if unreadable).
- Code exchange or user-info call failed: **302** to `/<from>?google=unavailable`.

## GET `/api/identity/google/complete`

Finishes sign-in from the `ep_external` cookie. Always deletes `ep_external`.

- **Not configured**: when Google sign-in is not configured, the external cookie scheme does not exist, so
  `complete` checks the configured providers first and answers **302** to `/login?google=unavailable` without
  authenticating.
- **Auth**: `AllowAnonymous` (reads the external cookie scheme explicitly); rate-limited with
  `IdentityRateLimiting.PolicyName`.
- Sends `GoogleSignInCommand` and maps the result:

| Result | Response |
|--------|----------|
| Success (`SignedIn`, `Created`, `Connected`) | Sets `ep_refresh_token` (same options as password sign-in: `HttpOnly`, `Secure`, `SameSite=Strict`, path `/api/identity`), **302** to `/auth/google/complete?returnTo=<encoded returnTo>` |
| No `ep_external` cookie (expired, reused) | **302** to `/login?google=cancelled` |
| `GoogleSignInError.EmailNotVerified` | **302** to `/<from>?google=unverified` |
| `GoogleSignInError.AccountDeactivated` | **302** to `/<from>?google=deactivated` |
| `GoogleSignInError.AlreadyConnected` | **302** to `/<from>?google=conflict` |
| Validation failure (no e-mail, bad `sub`) | **302** to `/<from>?google=cancelled` (spec US1 scenario 3: refusing to share the e-mail address reads as cancelled) |
| Rate-limited | **302** to `/login?google=rate-limited` |

No token, e-mail address or Google value ever appears in a redirect URL. The response has no body.

## Existing endpoints used unchanged

- `POST /api/identity/refresh`: called by the SPA's `/auth/google/complete` page to get the access token from
  the refresh cookie. Response as today (`accessToken`, `expiresIn`, ...).
- `POST /api/identity/logout`: signs out a Google-created session exactly like any other.

## Failure codes (closed set)

`cancelled`, `unverified`, `deactivated`, `conflict`, `unavailable`, `rate-limited`. The frontend shows a translated
message for each and ignores any other value.

## Configuration

| Key | Notes |
|-----|-------|
| `Authentication:Google:ClientId` | User Secrets / environment only. |
| `Authentication:Google:ClientSecret` | User Secrets / environment only. Never logged. |

Both missing or empty → Google not registered, `providers: []`.
