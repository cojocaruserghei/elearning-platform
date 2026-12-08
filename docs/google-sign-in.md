# Google sign-in

Spec: [specs/023-google-sign-in](../specs/023-google-sign-in/spec.md). Visitors can create an account or sign
in with "Continue with Google". An existing account whose e-mail address matches a verified Google address is
connected automatically, and its owner gets one warning e-mail.

## Turning it on

1. In Google Cloud Console, create an OAuth client of type **Web application**:
   - Authorized JavaScript origin: the SPA's origin, for local development `http://localhost:5173`.
   - Authorized redirect URI: `<SPA origin>/api/identity/google/callback`, for local development
     `http://localhost:5173/api/identity/google/callback`.
   - Scopes: `openid`, `email`, `profile`. While the consent screen is in "Testing", add your test accounts.
2. Give the API the client id and secret. Never commit them.

   ```powershell
   dotnet user-secrets set "Authentication:Google:ClientId" "<client id>" --project src/EducationPlatform.Api
   ```

   ```powershell
   dotnet user-secrets set "Authentication:Google:ClientSecret" "<client secret>" --project src/EducationPlatform.Api
   ```

   Elsewhere, use the environment variables `Authentication__Google__ClientId` and
   `Authentication__Google__ClientSecret` (see `.env.example`).
3. Restart the API. `GET /api/identity/external-providers` now lists `Google` and the button appears.

Without both values, Google sign-in is off: the button is hidden and e-mail and password work as before.

## Where it works

- Open the app on `http://localhost:5173`, not `http://127.0.0.1:5173`. Google refuses redirect URIs on a bare IP
  address, so the button is hidden there and on the local-network setup (`https://<LAN_IP>:8443`,
  [local-network.md](local-network.md)).
- The browser reaches `/api` through the SPA's origin (the Vite proxy keeps the `Host` header). A deployed
  reverse proxy must forward `X-Forwarded-Proto` and `X-Forwarded-Host`, or serve the API on the public host
  name, so the API builds the right redirect URI.

## What is stored

Only the connection (provider `Google` and Google's account id) in `AspNetUserLogins`. Google's tokens are never
stored, and logs hold only the outcome and the platform user id.
