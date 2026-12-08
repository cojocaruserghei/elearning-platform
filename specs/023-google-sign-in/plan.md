# Implementation Plan: Google Sign-In

**Branch**: `023-google-sign-in` | **Date**: 2026-12-08 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/023-google-sign-in/spec.md`

## Summary

Visitors can create an account or sign in with "Continue with Google" on the sign-in and sign-up pages. A
verified Google e-mail that matches an existing account connects it automatically, for every role, and sends the
owner one warning e-mail.

The API runs Google's OAuth authorization code flow with Microsoft's Google authentication handler:
- `start` sends the browser to Google; Google returns to the handler's callback, which keeps the Google identity
  in a short-lived external cookie.
- `complete` sends a MediatR `GoogleSignInCommand`. It finds the account by Google's stable id, else by verified
  e-mail (connect), else creates a Student with no password. It then issues the same refresh and access tokens as
  a password sign-in and sets the existing refresh cookie.
- The SPA's `/auth/google/complete` page calls the existing refresh endpoint and continues to `returnTo`.

No token travels in a URL and none from Google is stored. Logins use the existing `AspNetUserLogins` table, so
there is no schema change. The button is shown only when Google is configured and the page is on `localhost` or
a domain name. Details: [research.md](research.md).

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`, SDK per `global.json`); TypeScript 6 for the frontend

**Primary Dependencies**: ASP.NET Core, FastEndpoints 9, MediatR 15, FluentValidation 12, EF Core 11 + Npgsql,
ASP.NET Identity (bearer tokens), Fluid (e-mail templates); frontend: React 19, TanStack Query 5, React Router 7,
i18next. **One new package**: `Microsoft.AspNetCore.Authentication.Google` 11.0.0 in Infrastructure (justified
under Complexity Tracking). No new npm package.

**Storage**: PostgreSQL, existing tables only (`AspNetUsers`, `AspNetUserLogins`, `AspNetUserRoles`, refresh
tokens, `EmailOutbox`).

**Testing**:
- **Backend**: xUnit + Moq unit tests for the handler, validator, endpoints and host/return-path helpers;
  integration tests in `tests/EducationPlatform.IntegrationTests` (`PostgresFixture`) for the identity service's
  new methods and the atomic login + outbox save; architecture tests.
- **Frontend**: Vitest + Testing Library for the host check, the button, the failure messages and the completion
  page.

**Target Platform**: Web API (Kestrel, Aspire AppHost) + browser SPA

**Project Type**: Web application (Clean Architecture backend + React SPA)

**Layers touched**: Application, Infrastructure, Api, Web. Domain is untouched (identity lives in
Infrastructure).

**Schema change**: No

**Performance Goals**: the platform's part of a Google sign-in (callback + complete + refresh) under 1 second at
p95, so SC-001 (30 seconds end to end) is driven by the user's time at Google.

**Constraints**:
- No Google token stored or logged; no e-mail address, Google id, code or `state` in logs (FR-011).
- Nothing created and nobody signed in on any failure (FR-009).
- The warning e-mail commits with the connection and never blocks sign-in (FR-013).
- Password sign-in and sign-up unchanged (SC-005); the bearer scheme stays the default.
- Works only on `localhost` or a domain name (FR-001).

**Scale/Scope**: one provider; three anonymous endpoints, one SPA page, one button.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- [x] **I. Layers**:
  - `GoogleSignInCommand` and its handler live in Application and use Application interfaces only
    (`IIdentityService`, `IAuthTokenService`, `IEmailOutbox`, `IExternalSignInProviders`).
  - The Google handler and the external cookie are registered in Infrastructure (`AddGoogleSignIn`), which already
    references the ASP.NET Core framework. Api only reads the external cookie and calls MediatR.
  - Architecture tests stay green.
- [x] **II. Domain**: no entity change.
- [x] **III. Use cases**:
  - `Identity/UseCases/Commands/GoogleSignIn/` with Command, Handler, Validator, Result and Error;
    `Identity/UseCases/Queries/GetExternalProviders/` with Query, Handler, Result.
  - Refusals are `Result.Failure(GoogleSignInError.…)`, not exceptions. `TimeProvider` is injected for the
    e-mail's time.
- [x] **IV. Endpoints**:
  - `GetExternalProvidersEndpoint`, `GoogleSignInStartEndpoint` and `GoogleSignInCompleteEndpoint` in
    `Api/Endpoints/Identity/`, DTOs in `DTO/`.
  - They are anonymous like login and register. `start` and `complete` use the identity rate-limit policy.
  - Every `GoogleSignInError` is mapped, to a 302 redirect with a failure code instead of a 4xx status (justified
    under Complexity Tracking).
- [x] **V. Persistence**: no schema change. New `IIdentityService` methods (find by login, create a student with
  a login, add a login, has login) are implemented in `Infrastructure/Identity/IdentityService.cs` with
  `UserManager`.
- [x] **VI. Tests**: unit tests for the handler (each outcome and each error, the race retry, e-mail once), the
  validator, the endpoints' mapping and the return-path check; integration tests for the identity methods and
  the atomic save; frontend tests listed above.
- [x] **VII. Frontend**: code in `features/auth/{api,hooks,components}` and `pages/`; the providers call goes
  through `api-client` with a TanStack Query hook; the sign-in itself is a link (a page navigation, not HTTP from
  code); the completion page is a public route; en, ro and ru translations.
- [x] **VIII. External services**: the warning e-mail goes through `IEmailOutbox` with a new template. Google is a
  new external service, reached only by the official handler in Infrastructure.
- [x] **Quality gates**: `dotnet format`, `dotnet build`, unit, integration and architecture tests;
  `npm run lint`, `npm run build`, `npm test`.

**Result**: passes, with two justified deviations (a new package; redirects instead of status codes for two
navigation endpoints). Re-checked after Phase 1: unchanged.

## Project Structure

### Documentation (this feature)

```text
specs/023-google-sign-in/
├── spec.md
├── plan.md                         # This file
├── research.md                     # R1–R13
├── data-model.md                   # existing tables, transient state, command
├── quickstart.md                   # S1–S6
├── contracts/
│   ├── google-sign-in-api.md       # providers, start, callback, complete (Backend owns)
│   └── ui.md                       # button, host check, messages, completion page, translations
├── checklists/requirements.md
└── tasks.md                        # /speckit-tasks
```

### Source Code (repository root)

```text
src/
├── EducationPlatform.Application/Identity/
│   ├── Interfaces/
│   │   ├── IIdentityService.cs                                   # MODIFIED: FindByLoginAsync, CreateStudentWithLoginAsync, AddLoginAsync, HasLoginAsync
│   │   └── IExternalSignInProviders.cs                           # NEW: which providers are configured
│   ├── ExternalLoginProviders.cs                                 # NEW: "Google"
│   ├── Emails/GoogleAccountConnectedEmail.cs                     # NEW: warning e-mail model
│   └── UseCases/
│       ├── Commands/GoogleSignIn/                                # NEW: Command, Handler, Validator, Result, Error
│       └── Queries/GetExternalProviders/                         # NEW: Query, Handler, Result
├── EducationPlatform.Infrastructure/
│   ├── EducationPlatform.Infrastructure.csproj                   # MODIFIED: + Microsoft.AspNetCore.Authentication.Google
│   ├── Identity/
│   │   ├── IdentityService.cs                                    # MODIFIED: the new methods
│   │   ├── GoogleSignInOptions.cs                                # NEW: Authentication:Google section
│   │   └── ExternalSignInProviders.cs                            # NEW: IExternalSignInProviders from options
│   ├── Email/Templates/GoogleAccountConnected/                   # NEW: {en,ro,ru}.{subject,html,txt}.liquid
│   └── DependencyInjection.cs                                    # MODIFIED: DefaultScheme = Bearer; AddGoogleSignIn(configuration)
└── EducationPlatform.Api/
    ├── Endpoints/Identity/
    │   ├── GetExternalProvidersEndpoint.cs                       # NEW
    │   ├── GoogleSignInStartEndpoint.cs                          # NEW: validate, Challenge
    │   ├── GoogleSignInCompleteEndpoint.cs                       # NEW: external cookie → command → cookie + redirect
    │   ├── GoogleSignInRedirects.cs                              # NEW: failure codes, safe returnTo, from
    │   └── DTO/                                                  # NEW: ExternalProvidersResponse, GoogleSignInStartRequest
    ├── Services/IdentityRateLimiting.cs                          # MODIFIED: redirect instead of JSON 429 under /api/identity/google/
    └── Program.cs                                                # MODIFIED: AddGoogleSignIn

tests/
├── EducationPlatform.UnitTests/
│   ├── Application/Identity/GoogleSignInCommandHandlerTests.cs   # NEW
│   ├── Application/Identity/GoogleSignInCommandValidatorTests.cs # NEW
│   ├── Api/Endpoints/Identity/GoogleSignInEndpointsTests.cs      # NEW: error → redirect mapping, returnTo, not configured
│   └── Api/Endpoints/Identity/GoogleSignInRedirectsTests.cs      # NEW: failure codes, safe returnTo, from
└── EducationPlatform.IntegrationTests/
    └── Identity/
        ├── IdentityServiceExternalLoginTests.cs                  # NEW: login methods, login + outbox in one save
        └── IdentityRateLimitingTests.cs                          # MODIFIED: redirect for Google paths

frontend/education-platform-web/src/
├── features/auth/
│   ├── api/auth-api.ts                                           # MODIFIED: getExternalProviders
│   ├── hooks/use-external-providers.ts                           # NEW
│   ├── components/GoogleSignInButton.tsx                         # NEW
│   ├── components/GoogleSignInError.tsx                          # NEW: ?google= message
│   ├── google-host.ts                                            # NEW: isGoogleSignInHost
│   └── types.ts                                                  # MODIFIED: ExternalProvidersResponse
├── lib/api-client.ts                                             # MODIFIED: export refreshAccessToken
├── pages/
│   ├── LoginPage.tsx                                             # MODIFIED: button, divider, message
│   ├── RegisterPage.tsx                                          # MODIFIED: same
│   └── GoogleSignInCompletePage.tsx                              # NEW
├── App.tsx                                                       # MODIFIED: /auth/google/complete route
└── i18n/locales/{en,ro,ru}/translation.json                      # MODIFIED: auth.google.*
```

Platform: `.env.example` gets empty `Authentication__Google__ClientId` and `Authentication__Google__ClientSecret`
entries, and `docs/` a short Google setup note (from quickstart's prerequisites).

**Structure Decision**: the work splits by agent ownership (AGENTS.md).
- **Backend agent**: Application, Infrastructure, Api and the tests. It ships the API contract first.
- **Frontend agent**: everything under `frontend/`, mirroring `contracts/google-sign-in-api.md` in `types.ts` and
  `auth-api.ts`.
- **Platform agent**: `.env.example` and the docs note only. Ports, proxy and compose are unchanged.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| New NuGet package `Microsoft.AspNetCore.Authentication.Google` | The flow needs a protected `state`, a correlation cookie, PKCE, the code exchange and the user-info call (research R1). | Writing that by hand repeats Microsoft's maintained, versioned-with-the-framework handler and risks CSRF and replay bugs. Google's browser library would add a third-party script and an ID-token validation dependency instead. |
| `start` and `complete` answer refusals with a 302 redirect carrying a failure code, not a 4xx status (gate IV) | Both are reached by full-page navigation from Google's site; a 4xx would show a raw error page instead of the sign-in page with a translated message (FR-009). | A JSON error is unusable in a navigation. Each `GoogleSignInError` value is still mapped explicitly, one code per value, and tested. |
