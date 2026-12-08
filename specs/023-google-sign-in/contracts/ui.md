# Contract: Google Sign-In UI (023)

Frontend-only. Paths are under `frontend/education-platform-web/src/`. API: [google-sign-in-api.md](google-sign-in-api.md).

## Providers (`features/auth/api/auth-api.ts`, `features/auth/hooks/use-external-providers.ts`)

- `getExternalProviders()` calls `GET /api/identity/external-providers` through `api-client`, without auth.
- `useExternalProviders()` is a TanStack Query hook, key `['auth', 'external-providers']`,
  `staleTime: Infinity`, one retry. While loading or on error, Google counts as not available (no button, no
  error shown).
- Type in `features/auth/types.ts`: `ExternalProvidersResponse { providers: ExternalProvider[] }`,
  `ExternalProvider = 'Google'`.

## Host check (`features/auth/google-host.ts`)

`isGoogleSignInHost(hostname)` is `false` for an IPv4 address (`192.168.1.20`) or an IPv6 literal (`[::1]`,
`::1`), and `true` for `localhost` and domain names. Unit-tested.

## GoogleSignInButton (`features/auth/components/GoogleSignInButton.tsx`)

- Props: `from: 'login' | 'register'`, `returnTo: string` (already passed through `safeReturnTo`).
- Rendered only when `useExternalProviders()` lists `Google` **and** `isGoogleSignInHost(window.location.hostname)`.
- An `<a>` to `/api/identity/google/start?from=…&returnTo=…&language=…` (prefixed with `apiBaseUrl`
  from `lib/api-client.ts`), with `URLSearchParams` encoding. `language` is the current i18next language (`en`, `ro`, `ru`).
- Looks as Google's branding rules ask for "Continue with Google": the multicolour "G" logo (inline SVG,
  `aria-hidden`), white background, 1 px grey border, dark text, full width like the form's submit button, at
  least 44 px tall.
- **Working state** after the press: a spinner replaces the logo, the text says "Connecting to Google…",
  `aria-busy="true"` and `aria-disabled="true"`, and further clicks are prevented. It resets on the window's
  `pageshow` event (Back from Google).
- Visible focus ring; the accessible name is the visible text.

## Sign-in and sign-up pages (`pages/LoginPage.tsx`, `pages/RegisterPage.tsx`)

- The button sits above the existing form, followed by a divider with the text "or". The form itself does not
  change. Without the button, the divider is not shown either.
- **Failure message**: when the address has `?google=<code>` from the closed set, show a translated alert
  (`role="alert"`) above the button, then remove `google` from the address with `replace` navigation so a
  reload does not show it again. Unknown codes are ignored.

| Code | Message key |
|------|-------------|
| `cancelled` | `auth.google.errors.cancelled` |
| `unverified` | `auth.google.errors.unverified` |
| `deactivated` | `auth.google.errors.deactivated` |
| `conflict` | `auth.google.errors.conflict` |
| `unavailable` | `auth.google.errors.unavailable` |
| `rate-limited` | `auth.google.errors.rateLimited` |

## Completion page (`pages/GoogleSignInCompletePage.tsx`, route `/auth/google/complete`)

- A public route (outside the signed-in guard), added in `App.tsx`.
- On mount, calls `refreshAccessToken()` once (the refresh cookie was just set). That function in `lib/api-client.ts`
  is exported for this (it is module-private today); it already saves the tokens through `tokenStorage` and shares
  one in-flight refresh. Then it navigates with `replace` to `safeReturnTo(returnTo)`.
- While working: a centred spinner and "Signing you in…" in a polite live region.
- If refresh fails: navigate with `replace` to `/login?google=cancelled`.
- Runs once even under React Strict Mode's double effects (a ref guard).

## Translations (en, ro, ru)

New keys under `auth.google`:

- `continue` ("Continue with Google")
- `connecting` ("Connecting to Google…")
- `completing` ("Signing you in…")
- `or` ("or")
- `errors.cancelled` ("Google sign-in was cancelled. Please try again.")
- `errors.unverified` ("Your Google e-mail address is not verified, so it cannot be used here.")
- `errors.deactivated` ("This account is deactivated. Contact an administrator.")
- `errors.conflict` ("This account is already connected to a different Google account.")
- `errors.unavailable` ("Google sign-in is not available right now. Use your e-mail and password instead.")
- `errors.rateLimited` ("Too many attempts. Wait a minute and try again.")

The button text stays "Continue with Google" in each language's translation, as Google's rules allow localized
text.

## Warning e-mail (Backend templates, listed here for the translators)

`Infrastructure/Email/Templates/GoogleAccountConnected/{en,ro,ru}.{subject,html,txt}.liquid`:

- Subject: "Your account was connected to Google".
- Body: the account's e-mail address, the date and time (UTC), "You can now sign in with Google.", and "If this
  was not you, contact an administrator right away." No link.
