# Data Model: Google Sign-In (023)

**No schema change and no migration.** Every table this feature writes already exists from the identity
migration (005). Rules: [research.md](research.md) R5, R6.

## ApplicationUser (Infrastructure, `AspNetUsers`, EXTENSION in use only)

| Field | Rule in 023 |
|-------|-------------|
| `Email` / `NormalizedEmail` | Unique (`RequireUniqueEmail`). The match for connecting an existing account (R5 step 3). Never changed by a Google sign-in, even if the Google address changed (FR-006). |
| `PasswordHash` | `null` for an account created with Google (BR-003). Password sign-in then fails as for a wrong password. |
| `EmailConfirmed` | `true` for an account created with Google (Google verified it). |
| `DisplayName` | The Google `name`; the e-mail address when Google sends none. |
| `PreferredLanguage` | `en`, `ro` or `ru`, from `start`; `en` when missing or another value. For a connected account it stays as it was and chooses the warning e-mail's language (`en` if not set). |
| `IsActive` | `false` blocks Google sign-in and blocks creating a new account for that address (FR-007, BR-002). |
| Role | `Student` for an account created with Google (BR-001). Unchanged for a connected account. |

## External sign-in connection (`AspNetUserLogins`, existing Identity table)

| Field | Value |
|-------|-------|
| `LoginProvider` | `Google` (constant `ExternalLoginProviders.Google`) |
| `ProviderKey` | Google's `sub` claim (stable account id, FR-006). Not shown or logged. |
| `ProviderDisplayName` | `Google` |
| `UserId` | The platform account |

- **Primary key** (`LoginProvider`, `ProviderKey`): one Google account maps to at most one platform account.
- **At most one Google connection per account** (BR-004): checked by `GoogleSignInCommandHandler`, not by an
  index.
- **Lifecycle**: created on the first Google sign-in (created or connected); never removed in 023 (unlinking is out
  of scope); deleted with its account (existing cascade).

## Refresh token (existing, 005)

Issued by `IAuthTokenService.IssueAsync` exactly as for a password sign-in and set in the `ep_refresh_token`
cookie. No change.

## Warning e-mail (existing outbox, new message)

`GoogleAccountConnectedEmail` (Application) → one `EmailOutbox` row, enqueued in the same save as the new login
(R6).

| Model field | Value |
|-------------|-------|
| `AccountEmail` | The account's e-mail address (it is also the recipient) |
| `DisplayName` | The account's display name, for the greeting |
| `ConnectedAt` | `TimeProvider.GetUtcNow()` |

Template `GoogleAccountConnected`, language = the account's `PreferredLanguage`.

## Transient state (not stored in the database)

| Item | Where | Lifetime | Contents |
|------|-------|----------|----------|
| Authentication properties | Google `state` parameter, protected by Data Protection | One round trip | `from` (`login`/`register`), `returnTo` (local path), `language`, `RedirectUri` = `/api/identity/google/complete` |
| Correlation and PKCE cookies | Set by the Google handler | One round trip | Handler-owned |
| `ep_external` | Cookie, `HttpOnly`, `Secure`, `SameSite=Lax`, path `/api/identity/google` | 5 minutes, deleted by `complete` | `sub`, `email`, `email_verified`, `name` |

Google's access and refresh tokens are never stored (`SaveTokens = false`, FR-011).

## Command and result (Application)

`GoogleSignInCommand`:

| Field | Validation |
|-------|------------|
| `ProviderKey` | Required, at most 255 characters |
| `Email` | Required, valid e-mail, at most `IdentityRules.MaxEmailLength` (256) |
| `EmailVerified` | Boolean |
| `DisplayName` | Optional; trimmed; cut to `IdentityRules.MaxDisplayNameLength` (256) |
| `PreferredLanguage` | Optional; `en`, `ro` or `ru` |

`GoogleSignInResult`: `Tokens` and `Outcome` (`SignedIn`, `Created`, `Connected`).

`GoogleSignInError`: `EmailNotVerified`, `AccountDeactivated`, `AlreadyConnected`.

## State transitions of an account's Google connection

```text
(none) ──first Google sign-in, verified e-mail matches──▶ Connected  [warning e-mail sent once]
(no account) ──first Google sign-in, no match──▶ Created + Connected  [no e-mail]
Connected ──later Google sign-ins (found by sub)──▶ Connected  [no e-mail]
Connected ──Google sign-in with another sub, same e-mail──▶ refused (AlreadyConnected), nothing changes
```
