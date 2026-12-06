# Implementation Plan: Course Materials and FAQ

**Branch**: `012-course-materials` (not created yet; work continues on `develop`) | **Date**: 2026-12-06 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `/specs/012-course-materials/spec.md`

**Note**: This template is filled in by the `/speckit-plan` command; its definition describes the execution workflow.

## Summary

Course staff upload documents to a course, and enrolled students list and download them. Course staff
also keep an FAQ that enrolled students read as an accordion.

- **Storage**: a new `IFileStorage` interface with S3 (MinIO, AWS S3) and Azure Blob providers, chosen by
  configuration (research R1, R2). Files never go into PostgreSQL.
- **Upload**: multipart through the API, at most 25 MB. The extension and the magic bytes must both
  match the allowed list (R3, R4). A per-course quota of 1 GB is checked under an advisory lock, so two
  uploads can't both take the last space (R5).
- **Scanning**: every file is scanned by ClamAV in a 015 background job before students can see it.
  Scanning fails closed: only `Clean` files are ever listed to students or downloadable (R6).
- **Downloads**: a URL signed for 5 minutes, issued after the access check, always as an attachment (R9).
- **Notifications**: `MaterialAdded`, `FaqUpdated` and `MaterialRejected` through 011, whose types and
  payloads already exist (R7).
- **Frontend**: Materials and FAQ tabs on the management page, and Materials and FAQ sections on the
  student course view, with per-file upload progress (R13).
- **Platform**: MinIO and ClamAV in `compose.yaml` and the AppHost (R14).

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`, SDK per `global.json`); TypeScript 6 for the frontend

**Primary Dependencies**: ASP.NET Core, FastEndpoints 9, MediatR 15, FluentValidation 12, EF Core 11 + Npgsql, Hangfire (015), Fluid (011 emails); frontend: React 19, Vite 8, Tailwind 4, TanStack Query 5, React Router 7, i18next, lucide-react, react-markdown.
**New dependencies** (Infrastructure only): `AWSSDK.S3`, `Azure.Storage.Blobs`; tests: `Testcontainers.Minio`, `Testcontainers.Azurite`. No new frontend dependency.

**Storage**: PostgreSQL 17 for the `CourseMaterials` and `CourseFaqItems` rows; S3-compatible storage (MinIO locally) or Azure Blob Storage for the files.

**Testing**: xUnit + Moq (`tests/EducationPlatform.UnitTests`), Testcontainers integration tests (PostgreSQL, MinIO, Azurite, ClamAV), NetArchTest; Vitest for the frontend

**Target Platform**: Web API (Kestrel, Aspire AppHost) + browser SPA

**Project Type**: Web application (Clean Architecture backend + React SPA)

**Layers touched**:
- **Domain**: `CourseMaterial`, `CourseFaqItem`, `ScanStatus`.
- **Application**: `IFileStorage`, `IMalwareScanner`, the materials and FAQ use cases, the scan and delete
  jobs, the type detector, `CourseContentAccess`, `CourseContentNotifier`, three email templates, and
  `IUnitOfWork.ExecuteInTransactionAsync`.
- **Infrastructure**: storage providers, the ClamAV client, repositories, EF configurations, the
  migration, job registrations and health checks.
- **Api**: nine endpoints.
- **Web**: `features/materials`, `features/faq`, the course page tabs and sections, `api-client.upload`,
  translations.
- **Platform**: `compose.yaml`, AppHost, `.env.example`, `docs/`.

**Schema change**: Yes. Migration `AddCourseMaterialsAndFaq`: two tables with `Restrict` foreign keys to
`Courses` (and to `AspNetUsers` for `UploadedById`). See [data-model.md](./data-model.md).

**Performance Goals**:
- SC-001: a clean 10 MB PDF is listed to students within 2 minutes. The scan job runs right after the
  commit, and a 10 MB scan takes seconds (R6).
- Lists read one course's rows through an index on `(CourseId, UploadedAt)` and `(CourseId, SortOrder)`.

**Constraints**:
- Files up to 25 MB, refused before the body is read in full (R3).
- Quota of 1 GB per course by default, counting Pending and Clean (FR-004).
- Only `Clean` files are listed to students or downloadable (FR-005).
- Signed URLs live 5 minutes (FR-007).
- No changes on Archived courses (FR-006).

**Scale/Scope**: Tens of files and FAQ entries per course. Each upload is one request with one file. The
frontend sends at most two at a time.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

Gates come from `.specify/memory/constitution.md`:

- [x] **I. Layers**:
  - `IFileStorage`, `IMalwareScanner` and the repository interfaces live in Application and use only BCL
    types (`Stream`, `Uri`).
  - The AWS and Azure SDKs, the clamd client and EF stay in Infrastructure.
  - The type detector uses `System.IO.Compression` only (BCL).
- [x] **II. Domain**:
  - `CourseMaterial` and `CourseFaqItem` are sealed and have factories that check their inputs.
  - Status changes go through methods (`MarkClean(now)`, `MarkInfected(now)`), and the edit and move
    methods take the time as an argument.
  - `ScanStatus` is an enum in `Domain/Enums`.
- [x] **III. Use cases**:
  - One folder per use case under `Application/Courses/Materials` and `Application/Courses/Faq`, each
    with Command or Query, Handler, Validator, Result and Error.
  - Quota, Archived and access failures are `Result` failures. Time comes from `TimeProvider`, the
    caller from `ICurrentUser`.
  - Jobs are `IJob` records holding IDs only, with idempotent handlers.
- [x] **IV. Endpoints**:
  - Nine thin FastEndpoints classes with DTOs in `DTO/`, all on the `AuthenticatedUser` policy.
    Ownership and enrollment are checked in handlers (R8).
  - Error mapping: `NotFound` → 404, `Forbidden` → 403, `CourseArchived`, `QuotaExceeded`,
    `NotAvailable` and `FaqLimitReached` → 409, and file and order errors → 400.
  - The upload endpoint only turns `IFormFile` into a stream and a file name.
- [x] **V. Persistence**: two `IEntityTypeConfiguration` classes, repositories in
  `Persistence/Repositories`, one migration. Storage and ClamAV secrets come from user secrets or the
  environment.
- [x] **VI. Tests**:
  - Unit tests for the entities, handlers, validators, endpoints, type detector and clamd client.
  - Integration tests for the repositories, the quota race, both storage providers and EICAR (R14).
  - Vitest tests for the upload queue and size formatting.
- [x] **VII. Frontend**:
  - `features/materials` and `features/faq` with `{api,hooks,components}` and `types.ts`.
  - HTTP goes through `api-client.ts`, including the new `upload` function.
  - Translations in en, ro and ru.
- [x] **VIII. External services**:
  - Storage and ClamAV are new local services in `compose.yaml` and the AppHost.
  - Email goes through 011's publisher and 009's outbox. Background work goes through 015's jobs.
- [x] **Quality gates**: `dotnet format`, the build, the unit, architecture and integration tests, and
  `npm run lint`, `npm run build` and `npm run test`.

**Post-design re-check (after Phase 1)**: still passes.
- **New dependencies**: the two storage SDKs are needed by FR-001 and are listed in Complexity Tracking.
- **Contracts**: the API contracts are new endpoints, owned by Backend (AGENTS.md).
- **Platform**: the platform changes go to the Platform agent's files (`compose.yaml`, AppHost,
  `.env.example`, `docs/`).
- **Spec changes**: three need the spec owner's confirmation; see research, Open points.

## Project Structure

### Documentation (this feature)

```text
specs/012-course-materials/
├── plan.md                    # This file
├── research.md                # Phase 0: R1–R14
├── data-model.md              # Phase 1: entities, tables, interfaces, settings, frontend types
├── quickstart.md              # Phase 1: validation run
├── contracts/
│   ├── materials-api.md       # upload, list, download, delete
│   ├── faq-api.md             # list, add, edit, reorder, delete
│   └── course-content-ui.md   # management tabs and student sections
├── checklists/                # existing, reviewer-owned
└── tasks.md                   # Phase 2 (/speckit-tasks, not created here)
```

### Source Code (repository root)

```text
src/
├── EducationPlatform.Domain/
│   ├── Entities/CourseMaterial.cs                  # NEW
│   ├── Entities/CourseFaqItem.cs                   # NEW
│   └── Enums/ScanStatus.cs                         # NEW
├── EducationPlatform.Application/
│   ├── Common/Interfaces/
│   │   ├── IFileStorage.cs                         # NEW (+ SignedUrl record)
│   │   ├── IMalwareScanner.cs                      # NEW (+ ScanResult)
│   │   └── IUnitOfWork.cs                          # MODIFIED: + ExecuteInTransactionAsync
│   ├── Common/Storage/StorageKeys.cs               # NEW
│   ├── Courses/
│   │   ├── Interfaces/ICourseMaterialRepository.cs # NEW
│   │   ├── Interfaces/ICourseFaqRepository.cs      # NEW
│   │   ├── Interfaces/ICourseRepository.cs         # (HasContentAsync contract unchanged)
│   │   ├── Services/CourseContentAccess.cs         # NEW: read/change rules (R8)
│   │   ├── Materials/
│   │   │   ├── FileTypeDetector.cs                 # NEW: R4
│   │   │   ├── MaterialOptions.cs                  # NEW: quota, max size
│   │   │   ├── Jobs/ScanCourseMaterialJob.cs (+Handler)      # NEW
│   │   │   ├── Jobs/DeleteStoredFileJob.cs (+Handler)        # NEW
│   │   │   ├── Jobs/RescanPendingMaterialsJob.cs           # NEW: IRecurringJob
│   │   │   └── UseCases/
│   │   │       ├── Commands/UploadCourseMaterial/  # NEW
│   │   │       ├── Commands/DeleteCourseMaterial/  # NEW
│   │   │       ├── Queries/GetCourseMaterials/     # NEW
│   │   │       └── Queries/GetMaterialDownload/    # NEW
│   │   └── Faq/UseCases/
│   │       ├── Commands/AddFaqItem/                # NEW
│   │       ├── Commands/UpdateFaqItem/             # NEW
│   │       ├── Commands/ReorderFaqItems/           # NEW
│   │       ├── Commands/DeleteFaqItem/             # NEW
│   │       └── Queries/GetCourseFaq/               # NEW
│   └── Notifications/
│       ├── Services/CourseContentNotifier.cs       # NEW: R7, next to SessionChangeNotifier
│       └── Emails/
│       ├── MaterialAddedEmail.cs                   # NEW
│       ├── FaqUpdatedEmail.cs                      # NEW
│       └── MaterialRejectedEmail.cs                # NEW
├── EducationPlatform.Infrastructure/
│   ├── Storage/
│   │   ├── StorageOptions.cs (+Validator)          # NEW
│   │   ├── S3FileStorage.cs                        # NEW
│   │   ├── AzureBlobFileStorage.cs                 # NEW
│   │   ├── StorageBucketInitializer.cs             # NEW: Development only
│   │   └── StorageServiceCollectionExtensions.cs   # NEW
│   ├── Scanning/
│   │   ├── ClamAvOptions.cs                        # NEW
│   │   └── ClamAvScanner.cs                        # NEW: INSTREAM client
│   ├── HealthChecks/StorageHealthCheck.cs          # NEW
│   ├── HealthChecks/ClamAvHealthCheck.cs           # NEW
│   ├── Persistence/
│   │   ├── Configurations/CourseMaterialConfiguration.cs   # NEW
│   │   ├── Configurations/CourseFaqItemConfiguration.cs    # NEW
│   │   ├── Repositories/CourseMaterialRepository.cs        # NEW: incl. advisory lock
│   │   ├── Repositories/CourseFaqRepository.cs             # NEW
│   │   ├── Repositories/CourseRepository.cs                # MODIFIED: HasContentAsync counts both
│   │   ├── EducationPlatformDbContext.cs                   # MODIFIED: two DbSets; implements IUnitOfWork.ExecuteInTransactionAsync
│   │   └── Migrations/<timestamp>_AddCourseMaterialsAndFaq.cs  # NEW
│   └── DependencyInjection.cs                      # MODIFIED: storage, scanner, jobs, recurring job
└── EducationPlatform.Api/Endpoints/
    ├── Materials/                                  # NEW: 4 endpoints + DTO/
    └── Faq/                                        # NEW: 5 endpoints + DTO/

tests/
├── EducationPlatform.UnitTests/
│   ├── Domain/Entities/{CourseMaterialTests,CourseFaqItemTests}.cs
│   ├── Application/Courses/Materials/...           # detector, handlers, validators, jobs
│   ├── Application/Courses/Faq/...
│   ├── Api/Endpoints/{Materials,Faq}/...
│   └── Infrastructure/Scanning/ClamAvScannerTests.cs   # fake TCP listener
└── EducationPlatform.IntegrationTests/
    ├── Courses/CourseMaterialRepositoryTests.cs    # usage, quota race
    ├── Courses/CourseFaqRepositoryTests.cs
    ├── Storage/FileStorageContractTests.cs         # same tests on MinIO and Azurite
    └── Scanning/ClamAvEicarTests.cs                # [Trait("Category", "RequiresClamAv")]

frontend/education-platform-web/src/
├── lib/api-client.ts                               # MODIFIED: upload() with progress and abort
├── lib/format-bytes.ts (+test)                     # NEW
├── features/materials/
│   ├── types.ts, file-rules.ts (+test)             # NEW: allowed types, 25 MB, client pre-check
│   ├── api/materials-api.ts                        # NEW
│   ├── hooks/{use-materials,use-material-mutations,use-upload-queue}.ts   # NEW
│   └── components/{MaterialsTab,MaterialsSection,UploadDropZone,UploadQueue,MaterialRow,StorageUsageBar}.tsx  # NEW
├── features/faq/
│   ├── types.ts, api/faq-api.ts, hooks/{use-faq,use-faq-mutations}.ts     # NEW
│   └── components/{FaqTab,FaqSection,FaqAccordion,FaqItemForm}.tsx        # NEW
├── features/courses/components/CourseManagementView.tsx   # MODIFIED: + materials, faq tabs
├── features/courses/components/CourseStudentView.tsx      # MODIFIED: + two sections
├── features/notifications/notification-target.ts (+test)  # MODIFIED: FaqUpdated → ?tab=faq
└── i18n/locales/{en,ro,ru}/translation.json               # MODIFIED: materials.*, faq.*

compose.yaml                                        # MODIFIED (Platform): minio, clamav
src/EducationPlatform.AppHost/AppHost.cs            # MODIFIED (Platform)
.env.example, docs/                                 # MODIFIED (Platform)
```

**Structure Decision**:
- **Placement**: materials and FAQ live under `Application/Courses/` because both belong to a course and
  share its access rule. `IFileStorage` and `IMalwareScanner` go in `Common/Interfaces` because 013 and
  014 reuse them.
- **Endpoints**: in their own `Materials/` and `Faq/` folders, so the existing `Courses/` folder stays
  readable.
- **Order of work**:
  1. Platform: services and settings.
  2. Backend: the contract and the migration.
  3. Frontend.

## Complexity Tracking

| Item | Why needed | Simpler alternative rejected because |
|------|------------|--------------------------------------|
| `AWSSDK.S3` and `Azure.Storage.Blobs` (new Infrastructure dependencies) | FR-001 requires MinIO, AWS S3 and Azure Blob behind one interface | One SDK can't reach both S3 and Azure; a wrapper library adds a layer without removing either SDK (R2) |
| A hand-written clamd client | FR-005 needs ClamAV; the only .NET client package is unmaintained | The `INSTREAM` protocol is a few lines and is unit-tested against a fake listener (R6) |
| `pg_advisory_xact_lock` in a repository | The spec's quota race needs the check and the insert to be atomic | `SERIALIZABLE` needs retry logic; locking the `Courses` row blocks unrelated course updates (R5) |
| ClamAV container (about 1.5 GB of memory locally) | FR-005 names ClamAV | No lighter scanner meets the spec; tests that need it are marked `RequiresClamAv` (R14) |
