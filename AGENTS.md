# AGENTS.md

Guidance for AI coding agents working in this repository. The binding rules are in
[`.specify/memory/constitution.md`](.specify/memory/constitution.md). Read it before changing code.

## Agents and Ownership

| Agent | Owns | Must not edit |
|-------|------|---------------|
| **Backend** | `src/` except `src/EducationPlatform.AppHost/` and `src/EducationPlatform.ServiceDefaults/`; `tests/`, `EducationPlatform.slnx`, `Directory.Build.props`, `global.json` | `frontend/` |
| **Frontend** | `frontend/education-platform-web/` | `src/`, `tests/` |
| **Platform** | `src/EducationPlatform.AppHost/`, `src/EducationPlatform.ServiceDefaults/`, `compose.yaml`, `infra/`, `.githooks/`, `docs/`, `.editorconfig`, `.env.example`, `.gitignore` | feature code in other folders |

Spec folders (`.specify/`, `specs/`) are shared, and any agent may update the spec artifacts for
the feature it is working on.

## Working Across the Boundary

- **Backend owns the API contract.** Backend changes a route, request, or response shape under
  `src/EducationPlatform.Api/Endpoints/<Feature>/DTO/` first. Frontend then updates
  `src/features/<feature>/types.ts` and `api/<feature>-api.ts` to match. Neither side changes the
  contract alone.
- The contract for a feature is written in its spec/plan (`specs/<feature>/contracts/`). Use it as the
  hand-off point between agents.
- Authorization policy names (`AdminOnly`, `TeacherOrAdmin`, `AuthenticatedUser`) and role names
  (`Admin`, `Teacher`, `Student`) are shared terms. Rename them only with both agents' changes in the
  same feature.
- Schema changes are Backend-only and always ship as an EF migration in
  `src/EducationPlatform.Infrastructure/Persistence/Migrations/`.
- Local service changes (ports, images, LiveKit config) are Platform work. Tell the other agents
  when they change, because `.env.example` and the frontend's `VITE_API_BASE_URL` may need updates.

## Backend Rules (summary)

- Layers: Domain ← Application ← Infrastructure ← Api. The architecture tests enforce this.
- One folder per use case: Command/Query, Handler, Validator, Result, Error. Return expected failures
  as `Result.Failure(...)` instead of throwing.
- Endpoints are thin FastEndpoints classes that map each `Error` value to an HTTP status.
- Inject `TimeProvider` and `ICurrentUser`. Never read the clock directly.

## Frontend Rules (summary)

- Code goes in `src/features/<feature>/{api,hooks,components}` and `src/pages`.
- All HTTP goes through `src/lib/api-client.ts`. Read server data with TanStack Query hooks.
- Translate all user-facing text, with keys added to `en`, `ro`, and `ru`.

## Before You Finish

```powershell
dotnet format EducationPlatform.slnx --verify-no-changes
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
```

If the frontend changed, run this from `frontend/education-platform-web`:

```powershell
npm run lint
npm run build
```
