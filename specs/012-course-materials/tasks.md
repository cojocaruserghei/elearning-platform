---

description: "Task list for 012 Course Materials and FAQ"
---

# Tasks: Course Materials and FAQ

**Input**: Design documents from `specs/012-course-materials/`

**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md),
[data-model.md](./data-model.md), [contracts/materials-api.md](./contracts/materials-api.md),
[contracts/faq-api.md](./contracts/faq-api.md),
[contracts/course-content-ui.md](./contracts/course-content-ui.md), [quickstart.md](./quickstart.md)

**Tests**: Included, for three reasons:
- Constitution Principle VI asks for unit tests on new entities, handlers, validators and endpoints.
- SC-002 ("the EICAR test file is never downloadable by a student (tested)") asks for a test by name.
- The quota race (Edge Cases), both storage providers (SC-003) and the clamd protocol can only be shown
  by integration tests or a fake listener.

**Organization**: Tasks are grouped by user story in the spec's priority order: US1 (P1), US2 (P1),
US3 (P2), US4 (P2). Story labels keep the spec's numbers.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on unfinished tasks)
- **[Story]**: The user story the task belongs to (US1–US4)
- Short forms below: `domain/` is `src/EducationPlatform.Domain/`, `app/` is
  `src/EducationPlatform.Application/`, `infra/` is `src/EducationPlatform.Infrastructure/`, `api/` is
  `src/EducationPlatform.Api/`, `web/` is `frontend/education-platform-web/src/`, `unit/` is
  `tests/EducationPlatform.UnitTests/`, `integ/` is `tests/EducationPlatform.IntegrationTests/`.
- Owners (AGENTS.md): Platform for Phase 2, Backend for `src/` and `tests/`, Frontend for `web/`.

## Commands

```powershell
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj
dotnet format EducationPlatform.slnx --verify-no-changes
dotnet ef migrations add AddCourseMaterialsAndFaq --project src/EducationPlatform.Infrastructure --output-dir Persistence/Migrations
```

From `frontend/education-platform-web`:

```powershell
npm run lint
npm run test
npm run build
```

---

## Phase 1: Setup

**Purpose**: A green baseline and the approved packages (plan.md Complexity Tracking).

- [X] T001 Run the build, unit, architecture and integration tests for `EducationPlatform.slnx` and
  record the test counts as the baseline (unit 1356, architecture 26, integration 138)
- [X] T002 [P] Run `npm run lint`, `npm run test` and `npm run build` in
  `frontend/education-platform-web` and record the test count (163)
- [X] T003 Add `AWSSDK.S3` and `Azure.Storage.Blobs` to
  `src/EducationPlatform.Infrastructure/EducationPlatform.Infrastructure.csproj` (research R2)
- [X] T004 [P] Add `Testcontainers.Azurite` to
  `tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj`. MinIO runs through
  the generic `ContainerBuilder`, because no `Testcontainers.Minio` build matches the 4.17 core package

---

## Phase 2: Platform (local services and settings)

**Purpose**: MinIO and ClamAV run locally, so storage and scanning can be exercised (research R14).
Platform agent; tell Backend and Frontend when it lands.

- [X] T005 Add `minio` (`cgr.dev/chainguard/minio`, ports 9000 and 9001 on 127.0.0.1, a named volume, health check)
  and `clamav` (`clamav/clamav:stable`, port 3310 on 127.0.0.1, `StreamMaxLength` 26M, health check
  that waits for clamd) to `compose.yaml`
- [X] T006 Add MinIO and ClamAV as external services in
  `src/EducationPlatform.AppHost/AppHost.cs`, the same way as LiveKit and Mailpit, and pass their
  endpoints to the API
- [X] T007 [P] Add `MINIO_ROOT_USER`, `MINIO_ROOT_PASSWORD` placeholders and the `Storage__*` and
  `ClamAv__*` keys to `.env.example` (data-model.md, Settings); no real secrets
- [X] T008 [P] Document the storage providers (S3/MinIO, AWS S3, Azure Blob), the bucket rule (no
  versioning), provider backup retention, the ClamAV memory and first-start time, and the
  `RequiresClamAv` test trait in `docs/storage-and-scanning.md`; state that the API creates the bucket only
  when `Storage:CreateBucketOnStartup` is on (Development), and operators create it elsewhere

**Checkpoint**: `docker compose up -d minio clamav` reports both healthy.

---

## Phase 3: Foundational (Blocking Prerequisites)

**Purpose**: Entities, tables, storage, the scanner client and the shared access rule that every story
needs.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete.

### Tests for the foundation

- [X] T009 [P] Entity tests for `CourseMaterial` in `unit/Domain/Entities/CourseMaterialTests.cs`:
  every factory rule for data-model.md `CourseMaterial.Title`, `CourseMaterial.Description`,
  `CourseMaterial.FileName`, `CourseMaterial.ContentType`, `CourseMaterial.SizeBytes`,
  `CourseMaterial.StorageKey`, `CourseMaterial.UploadedById`; `ScanStatus` starts `Pending`;
  `MarkClean`/`MarkInfected` set `CourseMaterial.ScannedAt` and throw when not `Pending`;
  `CountsTowardQuota` and `DisplayName`
- [X] T010 [P] Entity tests for `CourseFaqItem` in `unit/Domain/Entities/CourseFaqItemTests.cs`: the
  rules for data-model.md `CourseFaqItem.Question`, `CourseFaqItem.Answer`, `CourseFaqItem.SortOrder`;
  `Update` and `MoveTo` set `UpdatedAt`
- [X] T011 [P] `CourseContentAccess` tests in
  `unit/Application/Courses/Services/CourseContentAccessTests.cs` for the research R8 table: Admin,
  owner, Active-enrollment student, other teacher, other student, missing course; Archived course on
  change → `CourseArchived`
- [X] T012 [P] `ClamAvScanner` tests against a fake TCP listener in
  `unit/Infrastructure/Scanning/ClamAvScannerTests.cs`: chunked `zINSTREAM` framing, `stream: OK` →
  clean, `stream: X FOUND` → infected with signature, connection refused and timeout →
  `MalwareScannerUnavailableException`
- [X] T013 [P] Storage contract tests run once on MinIO and once on Azurite in
  `integ/Storage/FileStorageContractTests.cs`: put, open, delete (twice), missing object →
  `FileNotFoundException`, signed URL downloads the bytes with `Content-Disposition: attachment` and the
  given file name, and stops working after expiry
- [X] T014 [P] Repository tests in `integ/Courses/CourseMaterialRepositoryTests.cs`: list order and
  `cleanOnly`, `GetUsageBytesAsync` counts Pending and Clean only, `ListPendingOlderThanAsync`, and two
  parallel `ReserveQuotaAsync` calls in separate transactions for the last space → exactly one succeeds
- [X] T015 [P] Repository tests in `integ/Courses/CourseFaqRepositoryTests.cs`: ordering by
  `SortOrder` then `CreatedAt`, `CountAsync`, `GetMaxSortOrderAsync` on an empty course
- [X] T016 [P] Add `integ/Courses/CourseContentRepositoryTests.cs`: `HasContentAsync` is true with only a
  material, and with only an FAQ entry (research R12)
- [X] T017 [P] Transaction tests in `integ/Persistence/UnitOfWorkTransactionTests.cs` for
  `IUnitOfWork.ExecuteInTransactionAsync` (data-model.md): a throw inside `work` rolls back every row and
  hands no job to Hangfire; a normal return commits the rows and hands the scheduled job over only after
  the commit (no retrying execution strategy is configured in this project, so there is no retry case)

### Implementation for the foundation

- [X] T018 [P] Add `ScanStatus` (Pending=1, Clean=2, Infected=3) in `domain/Enums/ScanStatus.cs`
  (data-model.md `ScanStatus`)
- [X] T019 [P] Add sealed `CourseMaterial` with `Create`, `MarkClean`, `MarkInfected`,
  `CountsTowardQuota` and `DisplayName` in `domain/Entities/CourseMaterial.cs`, enforcing data-model.md
  `CourseMaterial.Id`, `CourseMaterial.CourseId`, `CourseMaterial.Title`, `CourseMaterial.Description`, `CourseMaterial.FileName`,
  `CourseMaterial.ContentType`, `CourseMaterial.SizeBytes`, `CourseMaterial.StorageKey`,
  `CourseMaterial.ScanStatus`, `CourseMaterial.UploadedById`, `CourseMaterial.UploadedAt`,
  `CourseMaterial.ScannedAt`
- [X] T020 [P] Add sealed `CourseFaqItem` with `Create`, `Update` and `MoveTo` in
  `domain/Entities/CourseFaqItem.cs`, enforcing data-model.md `CourseFaqItem.Id`,
  `CourseFaqItem.CourseId`, `CourseFaqItem.Question`,
  `CourseFaqItem.Answer`, `CourseFaqItem.SortOrder`, `CourseFaqItem.CreatedAt`, `CourseFaqItem.UpdatedAt`
- [X] T021 [P] Add `IFileStorage` and `SignedUrl` in `app/Common/Interfaces/IFileStorage.cs`, and
  `StorageKeys.CourseMaterial(courseId, materialId)` in `app/Common/Storage/StorageKeys.cs` (research
  R1, FR-002)
- [X] T022 [P] Add `IMalwareScanner`, `ScanResult` and `MalwareScannerUnavailableException` in
  `app/Common/Interfaces/IMalwareScanner.cs` (research R6)
- [X] T023 Add `ExecuteInTransactionAsync<T>` to `app/Common/Interfaces/IUnitOfWork.cs` and implement
  it in `infra/Persistence/EducationPlatformDbContext.cs` inside the execution strategy, committing on
  return and rolling back on throw (data-model.md, research R5); check that 015's pending-jobs
  interceptor still hands jobs over only after commit
- [X] T024 [P] Add `ICourseMaterialRepository` in `app/Courses/Interfaces/ICourseMaterialRepository.cs`
  and `ICourseFaqRepository` in `app/Courses/Interfaces/ICourseFaqRepository.cs` (data-model.md)
- [X] T025 [P] Add `MaterialOptions` (25 MB max, 5-minute download lifetime, quota from
  `Storage:CourseQuotaBytes`, allowed extensions and canonical MIME types) in
  `app/Courses/Materials/MaterialOptions.cs`
- [X] T026 Add `CourseContentAccess` (`ForReadAsync`, `ForChangeAsync` returning the R8 errors) in
  `app/Courses/Services/CourseContentAccess.cs` and register it in
  `infra/DependencyInjection.cs` next to the repositories (depends on T024)
- [X] T027 [P] EF configuration in `infra/Persistence/Configurations/CourseMaterialConfiguration.cs`:
  column sizes from data-model.md `CourseMaterial.*`, unique `StorageKey`, check `SizeBytes > 0`,
  `Restrict` FKs to `Courses` and `AspNetUsers`, index `(CourseId, UploadedAt)`, filtered index
  `(ScanStatus, UploadedAt) WHERE ScanStatus = 1`
- [X] T028 [P] EF configuration in `infra/Persistence/Configurations/CourseFaqItemConfiguration.cs`:
  column sizes from data-model.md `CourseFaqItem.*`, `Restrict` FK to `Courses`, index
  `(CourseId, SortOrder)`
- [X] T029 Add the two `DbSet`s to `infra/Persistence/EducationPlatformDbContext.cs`
- [X] T030 [P] Implement `CourseMaterialRepository` with `ReserveQuotaAsync` using
  `pg_advisory_xact_lock` on the course ID in `infra/Persistence/Repositories/CourseMaterialRepository.cs`
- [X] T031 [P] Implement `CourseFaqRepository` in `infra/Persistence/Repositories/CourseFaqRepository.cs`
- [X] T032 Make `HasContentAsync` also count materials and FAQ entries in
  `infra/Persistence/Repositories/CourseRepository.cs` (research R12)
- [X] T033 Create the migration `AddCourseMaterialsAndFaq` in `infra/Persistence/Migrations/` and
  review the generated SQL (two tables, FKs, indexes, check constraint)
- [X] T034 [P] Add `StorageOptions` with a validator (provider required; S3 or Azure section complete)
  in `infra/Storage/StorageOptions.cs`
- [X] T035 [P] Implement `S3FileStorage` (path-style for MinIO, `PublicServiceUrl` for signed URLs,
  `ResponseContentDisposition` with RFC 6266 `filename*`) in `infra/Storage/S3FileStorage.cs`
- [X] T036 [P] Implement `AzureBlobFileStorage` (SAS read URL with `ContentDisposition` and
  `ContentType`) in `infra/Storage/AzureBlobFileStorage.cs`
- [X] T037 Add `StorageBucketInitializer` (creates the bucket or container when
  `Storage:CreateBucketOnStartup`) in `infra/Storage/StorageBucketInitializer.cs` and
  `AddFileStorage(configuration)` choosing the provider by `Storage:Provider` in
  `infra/Storage/StorageServiceCollectionExtensions.cs` (depends on T034–T036)
- [X] T038 [P] Add `ClamAvOptions` in `infra/Scanning/ClamAvOptions.cs` and the `INSTREAM` client
  `ClamAvScanner` in `infra/Scanning/ClamAvScanner.cs` (research R6)
- [X] T039 [P] Add `StorageHealthCheck` and `ClamAvHealthCheck` (report Degraded, not Unhealthy) in
  `infra/HealthChecks/StorageHealthCheck.cs` and `infra/HealthChecks/ClamAvHealthCheck.cs`
- [X] T040 Register repositories, storage, scanner and health checks in
  `infra/DependencyInjection.cs`; add `Storage` and `ClamAv` sections for local MinIO and ClamAV to
  `api/appsettings.Development.json` (no secrets; keys come from user secrets)

**Checkpoint**: build, unit, architecture and the T013–T016 integration tests pass.

---

## Phase 4: User Story 1 - Upload materials (Priority: P1) 🎯 MVP

**Goal**: Owner or Admin uploads files; each is type-checked, counted against the quota, scanned, and
then marked Clean (students notified) or Infected (uploader notified, file deleted).

**Independent Test**: Upload a PDF as the owner through Swagger or the Materials tab; it shows
"Scanning", then turns Clean; the enrolled student gets one `MaterialAdded` notification. (Seeing it as
the student needs US2's list.)

### Tests for User Story 1

- [X] T041 [P] [US1] `FileTypeDetector` tests with small byte samples for every kind in research R4,
  renamed executables, `report.pdf.exe`, OOXML with the wrong main part, OOXML with `vbaProject.bin`,
  empty stream, in `unit/Application/Courses/Materials/FileTypeDetectorTests.cs`
- [X] T042 [P] [US1] Validator tests (title and description lengths per data-model.md
  `CourseMaterial.Title` and `CourseMaterial.Description`; file name required) in
  `unit/Application/Courses/Materials/UploadCourseMaterialCommandValidatorTests.cs`
- [X] T043 [P] [US1] Handler tests in
  `unit/Application/Courses/Materials/UploadCourseMaterialCommandHandlerTests.cs`: success stores the
  object under the server key and schedules `ScanCourseMaterialJob`; `NotFound`, `Forbidden`,
  `CourseArchived`, `TooLarge`, `EmptyFile`, `ExtensionNotAllowed`, `ContentMismatch`; pre-check
  `QuotaExceeded` stores nothing; reserve refusal deletes the stored object; a save failure deletes the
  object and rethrows
- [X] T044 [P] [US1] Scan job handler tests in
  `unit/Application/Courses/Materials/ScanCourseMaterialJobHandlerTests.cs`: missing or non-Pending →
  no-op; clean → `MarkClean` and `MaterialAdded` to Active-enrollment students with combine key
  `material-added:{courseId}`; infected → `MarkInfected`, `DeleteStoredFileJob` scheduled,
  `MaterialRejected` to the uploader, signature logged and not sent; scanner down → throws and stays
  Pending
- [X] T045 [P] [US1] Rescan job tests in
  `unit/Application/Courses/Materials/RescanPendingMaterialsJobTests.cs`: schedules scans for Pending
  older than 10 minutes (at most 100), logs an error for each older than 24 hours
- [X] T046 [P] [US1] `DeleteStoredFileJobHandler` tests (calls `DeleteAsync`; storage failure rethrows)
  in `unit/Application/Courses/Materials/DeleteStoredFileJobHandlerTests.cs`
- [X] T047 [P] [US1] `CourseContentNotifier` tests for the three requests in research R7 in
  `unit/Application/Notifications/CourseContentNotifierTests.cs`
- [X] T048 [P] [US1] Endpoint tests in `unit/Api/Endpoints/Materials/UploadCourseMaterialEndpointTests.cs`:
  201 with `Location`, and the status for every error in contracts/materials-api.md including the 409
  `quotaBytes`, `usedBytes`, `remainingBytes` extensions
- [X] T049 [P] [US1] EICAR test with `[Trait("Category", "RequiresClamAv")]` in
  `integ/Scanning/ClamAvEicarTests.cs`: the real scanner reports EICAR infected and a clean PDF clean;
  then the scan job on a stored EICAR material marks it Infected and deletes the object (SC-002)

### Implementation for User Story 1

- [X] T050 [P] [US1] Implement `FileTypeDetector` (BCL only, `System.IO.Compression` for OOXML) in
  `app/Courses/Materials/FileTypeDetector.cs`
- [X] T051 [P] [US1] Add `UploadCourseMaterialCommand` (course ID, stream, file name, length, title,
  description), Result and Error in `app/Courses/Materials/UseCases/Commands/UploadCourseMaterial/`
- [X] T052 [P] [US1] Add the validator in
  `app/Courses/Materials/UseCases/Commands/UploadCourseMaterial/UploadCourseMaterialCommandValidator.cs`
  (data-model.md `CourseMaterial.Title`, `CourseMaterial.Description`; file name sanitized per
  data-model.md `CourseMaterial.FileName`)
- [X] T053 [P] [US1] Add `ScanCourseMaterialJob` and `DeleteStoredFileJob` records with handlers in
  `app/Courses/Materials/Jobs/` (data-model.md, Jobs)
- [X] T054 [P] [US1] Add `RescanPendingMaterialsJob : IRecurringJob` in
  `app/Courses/Materials/Jobs/RescanPendingMaterialsJob.cs`
- [X] T055 [P] [US1] Add `CourseContentNotifier` in `app/Notifications/Services/CourseContentNotifier.cs`,
  next to `SessionChangeNotifier`, using the existing `MaterialAddedPayload` and `CourseContentPayload`
- [X] T056 [P] [US1] Add `MaterialAddedEmail` and `MaterialRejectedEmail` templates (en, ro, ru, link
  to `/courses/{id}?tab=materials`) in `app/Notifications/Emails/` and register them like
  `SessionScheduledEmail`
- [X] T057 [US1] Implement the handler following research R5's order in
  `app/Courses/Materials/UseCases/Commands/UploadCourseMaterial/UploadCourseMaterialCommandHandler.cs`
  (depends on T050–T053)
- [X] T058 [US1] Register `AddJob<ScanCourseMaterialJob, …>(maxAttempts: 10)`,
  `AddJob<DeleteStoredFileJob, …>(maxAttempts: 10)` and
  `AddRecurringJob<RescanPendingMaterialsJob>("materials.rescan-pending", "*/10 * * * *")` in
  `infra/DependencyInjection.cs`
- [X] T059 [P] [US1] Add `MaterialResponse` and the upload form request in `api/Endpoints/Materials/DTO/`
  (contracts/materials-api.md)
- [X] T060 [US1] Add `UploadCourseMaterialEndpoint` (`POST /api/courses/{courseId}/materials`,
  `AuthenticatedUser`, `AllowFileUploads`, `MaxRequestBodySize` 25 MB + 64 KB, one file, error mapping
  with quota extensions) in `api/Endpoints/Materials/UploadCourseMaterialEndpoint.cs`
- [X] T061 [P] [US1] Add `upload(path, formData, { onProgress, signal })` over `XMLHttpRequest` with
  the same token and refresh handling as `request()` in `web/lib/api-client.ts` (+ tests in
  `web/lib/api-client.test.ts`)
- [X] T062 [P] [US1] Add `formatBytes` in `web/lib/format-bytes.ts` with tests in
  `web/lib/format-bytes.test.ts` (KB, MB, GB in en, ro, ru)
- [X] T063 [P] [US1] Add materials types (data-model.md, Frontend types) in `web/features/materials/types.ts`
  and the allowed types, 25 MB rule and client pre-check in `web/features/materials/file-rules.ts`
  (+ `file-rules.test.ts`)
- [X] T064 [US1] Add `uploadMaterial` and `getMaterials` in `web/features/materials/api/materials-api.ts`
- [X] T065 [US1] Add `useUploadQueue` (two at a time, per-file progress, cancel, error key per
  contracts/course-content-ui.md table, invalidates the list) in
  `web/features/materials/hooks/use-upload-queue.ts` with tests in `use-upload-queue.test.ts`
- [X] T066 [US1] Add `useMaterials` (refetch every 5 s while any item is Pending) in
  `web/features/materials/hooks/use-materials.ts`
- [X] T067 [P] [US1] Add `UploadDropZone`, `UploadQueue` and `StorageUsageBar` in
  `web/features/materials/components/` per contracts/course-content-ui.md (Materials, staff, items 1–4)
- [X] T068 [US1] Add `MaterialRow` (status badges Scanning/Rejected) and `MaterialsTab` (usage bar, drop
  zone, queue, list, empty state, Archived notice) in `web/features/materials/components/`
- [X] T069 [US1] Add the `materials` tab after `students` in
  `web/features/courses/components/CourseManagementView.tsx`
- [X] T070 [P] [US1] Add `materials.*` keys (upload, errors, statuses, usage, empty) in
  `web/i18n/locales/{en,ro,ru}/translation.json`
- [X] T071 [US1] Component test for `MaterialsTab` (upload rows, error per file, Scanning badge, empty
  state) in `web/features/materials/components/MaterialsTab.test.tsx`

**Checkpoint**: US1 works on its own through Swagger and the Materials tab.

---

## Phase 5: User Story 2 - Open materials (Priority: P1)

**Goal**: Readers list materials and download them through a 5-minute signed URL; students see only
Clean files.

**Independent Test**: As an enrolled student, list materials and download one; a non-enrolled user gets
404.

### Tests for User Story 2

- [X] T072 [P] [US2] Query handler tests in
  `unit/Application/Courses/Materials/GetCourseMaterialsQueryHandlerTests.cs`: students get Clean only
  and no usage; staff get all statuses and usage; non-readers `NotFound`
- [X] T073 [P] [US2] Download handler tests in
  `unit/Application/Courses/Materials/GetMaterialDownloadQueryHandlerTests.cs`: Clean → URL with file
  name, content type and 5 minutes; student on Pending/Infected → `NotFound`; staff →
  `NotAvailable`; non-reader → `NotFound`; material in another course → `NotFound`
- [X] T074 [P] [US2] Endpoint tests in `unit/Api/Endpoints/Materials/GetCourseMaterialsEndpointTests.cs`
  and `unit/Api/Endpoints/Materials/GetMaterialDownloadEndpointTests.cs` (200, 404, 409)
- [X] T075 [P] [US2] Integration test in `integ/Courses/MaterialAccessTests.cs`: a material seeded as
  `Infected` (no real scan, no `RequiresClamAv` trait; T049 covers real scanning) is absent from the
  student list and its download returns 404, and a `Pending` one too (SC-002)

### Implementation for User Story 2

- [X] T076 [P] [US2] Add `GetCourseMaterialsQuery`, Result, Error and handler in
  `app/Courses/Materials/UseCases/Queries/GetCourseMaterials/`
- [X] T077 [P] [US2] Add `GetMaterialDownloadQuery`, Result, Error and handler in
  `app/Courses/Materials/UseCases/Queries/GetMaterialDownload/` (research R9)
- [X] T078 [US2] Add `GetCourseMaterialsEndpoint` and `GetMaterialDownloadEndpoint` with their DTOs in
  `api/Endpoints/Materials/` (contracts/materials-api.md); never log the signed URL
- [X] T079 [US2] Add `getMaterialDownload` to `web/features/materials/api/materials-api.ts` and a
  `useDownloadMaterial` mutation that starts the download in
  `web/features/materials/hooks/use-material-mutations.ts`
- [X] T080 [US2] Add the Download button (spinner, error toast with Retry) to
  `web/features/materials/components/MaterialRow.tsx`
- [X] T081 [US2] Add `MaterialsSection` (read-only Clean list, empty state) in
  `web/features/materials/components/MaterialsSection.tsx` and place it below the sessions in
  `web/features/courses/components/CourseStudentView.tsx`, scrolling to it for `?tab=materials`
- [X] T082 [P] [US2] Add the download and student-section keys in
  `web/i18n/locales/{en,ro,ru}/translation.json`
- [X] T083 [US2] Component test for `MaterialsSection` (only Clean, download call, empty state) in
  `web/features/materials/components/MaterialsSection.test.tsx`

**Checkpoint**: US1 and US2 together give the full upload → scan → download flow (the MVP).

---

## Phase 6: User Story 3 - Remove materials (Priority: P2)

**Goal**: Owner or Admin deletes a material; the row goes, the object is deleted by a job, and the
quota frees up.

**Independent Test**: Delete a material as the owner; it leaves the list, the usage drops, and the
object disappears from MinIO shortly after.

### Tests for User Story 3

- [X] T084 [P] [US3] Handler tests in
  `unit/Application/Courses/Materials/DeleteCourseMaterialCommandHandlerTests.cs`: success removes the
  row and schedules `DeleteStoredFileJob` for any status; `NotFound`, `Forbidden`, `CourseArchived`; no
  notification
- [X] T085 [P] [US3] Endpoint tests in
  `unit/Api/Endpoints/Materials/DeleteCourseMaterialEndpointTests.cs` (204, 403, 404, 409)

### Implementation for User Story 3

- [X] T086 [US3] Add `DeleteCourseMaterialCommand`, Result, Error and handler in
  `app/Courses/Materials/UseCases/Commands/DeleteCourseMaterial/` (research R10)
- [X] T087 [US3] Add `DeleteCourseMaterialEndpoint` (`DELETE /api/courses/{courseId}/materials/{materialId}`)
  in `api/Endpoints/Materials/DeleteCourseMaterialEndpoint.cs`
- [X] T088 [US3] Add `deleteMaterial` to `web/features/materials/api/materials-api.ts`, a
  `useDeleteMaterial` mutation in `web/features/materials/hooks/use-material-mutations.ts`, and the
  Delete action with a confirmation dialog in `web/features/materials/components/MaterialRow.tsx`
- [X] T089 [P] [US3] Add the delete keys in `web/i18n/locales/{en,ro,ru}/translation.json`

**Checkpoint**: US3 works on its own.

---

## Phase 7: User Story 4 - FAQ (Priority: P2)

**Goal**: Owner or Admin adds, edits, reorders and deletes FAQ entries; readers see an accordion;
students are notified on add and edit.

**Independent Test**: Add an FAQ entry as the owner; the enrolled student sees it in the accordion and
gets one `FaqUpdated` notification.

### Tests for User Story 4

- [X] T090 [P] [US4] Validator tests for add and update (data-model.md `CourseFaqItem.Question`,
  `CourseFaqItem.Answer`) and reorder (non-empty IDs) in `unit/Application/Courses/Faq/FaqValidatorTests.cs`
- [X] T091 [P] [US4] Handler tests in `unit/Application/Courses/Faq/`:
  - `AddFaqItemCommandHandlerTests.cs`: goes to `max + 1`, `FaqUpdated` to students, `FaqLimitReached` at
    100, `NotFound`, `Forbidden`, `CourseArchived`
  - `UpdateFaqItemCommandHandlerTests.cs`: updates and notifies; entry in another course → `NotFound`
  - `ReorderFaqItemsCommandHandlerTests.cs`: rewrites 0, 1, 2…; missing, extra or repeated IDs →
    `OrderMismatch`; no notification
  - `DeleteFaqItemCommandHandlerTests.cs`: removes; no notification
  - `GetCourseFaqQueryHandlerTests.cs`: ordered list for readers; non-readers `NotFound`
- [X] T092 [P] [US4] Endpoint tests for the five FAQ endpoints in `unit/Api/Endpoints/Faq/`, including
  that `PUT …/faq/order` doesn't match the `{itemId}` route

### Implementation for User Story 4

- [X] T093 [P] [US4] Add `GetCourseFaqQuery` (Result, Error, handler) in
  `app/Courses/Faq/UseCases/Queries/GetCourseFaq/`
- [X] T094 [P] [US4] Add `AddFaqItemCommand` (Result, Error, validator, handler) in
  `app/Courses/Faq/UseCases/Commands/AddFaqItem/`, enforcing data-model.md `CourseFaqItem.Question`,
  `CourseFaqItem.Answer`, `CourseFaqItem.SortOrder`, with the 100-entry limit of research R11
- [X] T095 [P] [US4] Add `UpdateFaqItemCommand` (Result, Error, validator, handler) in
  `app/Courses/Faq/UseCases/Commands/UpdateFaqItem/` (data-model.md `CourseFaqItem.Question`,
  `CourseFaqItem.Answer`)
- [X] T096 [P] [US4] Add `ReorderFaqItemsCommand` (Result, Error, validator, handler) in
  `app/Courses/Faq/UseCases/Commands/ReorderFaqItems/` (data-model.md `CourseFaqItem.SortOrder`)
- [X] T097 [P] [US4] Add `DeleteFaqItemCommand` (Result, Error, handler) in
  `app/Courses/Faq/UseCases/Commands/DeleteFaqItem/`
- [X] T098 [P] [US4] Add the `FaqUpdatedEmail` template (en, ro, ru, link to `/courses/{id}?tab=faq`) in
  `app/Notifications/Emails/FaqUpdatedEmail.cs` and the `FaqUpdated` request in
  `app/Notifications/Services/CourseContentNotifier.cs`
- [X] T099 [US4] Add the five endpoints with DTOs in `api/Endpoints/Faq/` (contracts/faq-api.md);
  constrain `{itemId:guid}`
- [X] T100 [P] [US4] Add FAQ types in `web/features/faq/types.ts` and calls in
  `web/features/faq/api/faq-api.ts`
- [X] T101 [US4] Add `useFaq` in `web/features/faq/hooks/use-faq.ts` and add, update, delete and
  optimistic reorder mutations in `web/features/faq/hooks/use-faq-mutations.ts`
- [X] T102 [US4] Add `FaqAccordion` (`<details>`, `MarkdownContent`) and `FaqSection` in
  `web/features/faq/components/`, and place the section in
  `web/features/courses/components/CourseStudentView.tsx` (`?tab=faq` scrolls to it)
- [X] T103 [US4] Add `FaqItemForm` (counters, existing Markdown editor) and `FaqTab` (add, edit,
  delete with confirmation, Move up/down with labels, limit hint, Archived notice) in
  `web/features/faq/components/`, and the `faq` tab in
  `web/features/courses/components/CourseManagementView.tsx`
- [X] T104 [US4] Point `FaqUpdated` to `?tab=faq` in `web/features/notifications/notification-target.ts`
  and update `notification-target.test.ts`
- [X] T105 [P] [US4] Add `faq.*` keys in `web/i18n/locales/{en,ro,ru}/translation.json`
- [X] T106 [US4] Component tests for `FaqTab` (move buttons send the full order, rollback on error) and
  `FaqSection` (accordion, empty state) in `web/features/faq/components/`

**Checkpoint**: all four stories work on their own.

---

## Phase 8: Polish & Cross-Cutting Concerns

- [X] T107 Check the request and job logs written by 012 code: no file names, signed URLs or virus
  signature names at Information level or above in request logs (research R14)
- [X] T108 [P] Add an Implementation Notes section to `specs/012-course-materials/spec.md` recording
  what the build changed against the spec, and the known gap: an object left without a row after a crash
  between store and insert (no cleanup sweep in 012). The planning decisions (HLS deferred to 013, FAQ as
  course content, 100-entry limit, 409 `NotAvailable`, 413) are already in Clarifications 2026-12-06
- [X] T109 `dotnet format EducationPlatform.slnx --verify-no-changes`
- [X] T110 `dotnet build EducationPlatform.slnx` and the unit and architecture tests
- [X] T111 Integration tests, with ClamAV running so the `RequiresClamAv` tests run too
- [X] T112 [P] `npm run lint`, `npm run test` and `npm run build` in `frontend/education-platform-web`
- [X] T113 [P] Check that every new key exists in en, ro and ru
- [X] T114 Run the [quickstart.md](./quickstart.md) manual scenarios against the running API and
  frontend, and record the results in the spec's Implementation Notes

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: none.
- **Platform (Phase 2)**: none; can run alongside Phase 1 and 3. Phase 3's integration tests T013 and
  US1's T049 need it.
- **Foundational (Phase 3)**: needs Setup. Blocks every story.
- **US1 (Phase 4)**: needs Foundational.
- **US2 (Phase 5)**: needs Foundational. Its frontend extends `MaterialRow` from US1 (T068); its backend
  is independent.
- **US3 (Phase 6)**: needs Foundational; its UI extends `MaterialRow` (T068).
- **US4 (Phase 7)**: needs Foundational only. Independent of US1–US3, apart from sharing
  `CourseContentNotifier` (T055) and the translation files.
- **Polish (Phase 8)**: after the stories you ship.

### Story completion order

US1 → US2 (the MVP), then US3 and US4 in either order or in parallel.

### Within each story

- Tests first, failing before the code.
- Domain → Application (command/query, validator, handler) → Infrastructure registration → Api endpoint
  → Frontend.
- `materials-api.ts`, `use-material-mutations.ts`, `MaterialRow.tsx` and the translation files are
  touched by several stories: change them one story at a time.

---

## Parallel Examples

### Foundational

```text
T009, T010, T011, T012 (unit tests)  |  T013, T014, T015, T016, T017 (integration tests)
T018, T019, T020, T021, T022, T024, T025 (domain and interfaces)
T027, T028, T030, T031, T034, T035, T036, T038, T039 (infrastructure files)
```

### User Story 1

```text
T041–T049 (tests, all different files)
T050, T051, T052, T053, T054, T055, T056, T059 (backend files)
T061, T062, T063, T067, T070 (frontend files)
```

### User Stories 3 and 4 after Foundational

```text
Backend: T086–T087 (US3) alongside T093–T099 (US4)
Frontend: T088 (US3) alongside T100–T106 (US4), translation files one at a time
```

---

## Implementation Strategy

### MVP first

1. Phase 1 Setup and Phase 2 Platform.
2. Phase 3 Foundational.
3. Phase 4 US1 and Phase 5 US2.
4. **Stop and validate**: quickstart scenarios 1–8.

### Incremental delivery

1. MVP (US1 + US2): staff upload, students download scanned files.
2. US3: staff remove files.
3. US4: FAQ.

### Agent hand-off (AGENTS.md)

- Platform delivers Phase 2 first and tells the others about the new ports and settings.
- Backend owns the contracts in `contracts/materials-api.md` and `contracts/faq-api.md`; Frontend starts
  each story's UI once that story's endpoints and DTOs exist.

---

## Notes

- [P] tasks touch different files and depend on no unfinished task.
- Never log or commit storage keys with secrets, access keys or signed URLs.
- Checklists in `checklists/` are reviewer-owned; don't change their markers.
- Commit only when asked.
