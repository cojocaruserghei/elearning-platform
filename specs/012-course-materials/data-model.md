# Data Model: Course Materials and FAQ

**Feature**: [spec.md](./spec.md) | **Research**: [research.md](./research.md)

## Domain

### `ScanStatus` (NEW enum, `Domain/Enums`)

| Value | Number | Meaning |
|-------|--------|---------|
| `Pending` | 1 | Stored, not scanned yet. Hidden from students. Counts toward the quota |
| `Clean` | 2 | Scanned, no threat. Visible to readers. Counts toward the quota |
| `Infected` | 3 | A threat was found; the file is deleted from storage. Row kept for history. Doesn't count |

Transitions: `Pending → Clean` and `Pending → Infected`, only through the scan job (research R6). No
other transition exists.

### `CourseMaterial` (NEW entity, `Domain/Entities`)

| Field | Type | Rules |
|-------|------|-------|
| `Id` | `Guid` | Set by the factory; also used in the storage key |
| `CourseId` | `Guid` | Required |
| `Title` | `string?` | Trimmed; empty becomes null; 1–200 characters when set |
| `Description` | `string?` | Trimmed; empty becomes null; at most 1000 characters |
| `FileName` | `string` | Required. Trimmed, control characters and path parts removed, at most 255 characters (research R9) |
| `ContentType` | `string` | The canonical MIME type of the extension (research R4), at most 200 characters |
| `SizeBytes` | `long` | 1 to 26,214,400 (25 MB) |
| `StorageKey` | `string` | `courses/{courseId}/materials/{id}`, at most 300 characters, unique |
| `ScanStatus` | `ScanStatus` | `Pending` at creation |
| `UploadedById` | `Guid` | Required |
| `UploadedAt` | `DateTimeOffset` | Required |
| `ScannedAt` | `DateTimeOffset?` | Set by `MarkClean` or `MarkInfected` |

- **Factory**: `CourseMaterial.Create(id, courseId, title, description, fileName, contentType, sizeBytes,
  storageKey, uploadedById, uploadedAt)`. It throws `ArgumentException` when a rule above is broken.
- **Methods**:
  - `MarkClean(DateTimeOffset now)` and `MarkInfected(DateTimeOffset now)`: valid only from `Pending`,
    else `InvalidOperationException`.
  - `CountsTowardQuota` (computed): `ScanStatus != Infected`.
  - `DisplayName` (computed): `Title ?? FileName`, used in notifications.

### `CourseFaqItem` (NEW entity, `Domain/Entities`)

| Field | Type | Rules |
|-------|------|-------|
| `Id` | `Guid` | |
| `CourseId` | `Guid` | Required |
| `Question` | `string` | Trimmed, 1–300 characters (US4 AC1) |
| `Answer` | `string` | Markdown, trimmed, 1–4000 characters |
| `SortOrder` | `int` | 0 or more; unique per course after each reorder |
| `CreatedAt`, `UpdatedAt` | `DateTimeOffset` | |

- **Factory**: `CourseFaqItem.Create(id, courseId, question, answer, sortOrder, now)`.
- **Methods**: `Update(question, answer, now)` and `MoveTo(sortOrder, now)`.

## Tables (migration `AddCourseMaterialsAndFaq`)

### `CourseMaterials`

| Column | Type | Notes |
|--------|------|-------|
| `Id` | `uuid` PK | |
| `CourseId` | `uuid` | FK → `Courses.Id`, `Restrict` |
| `Title` | `varchar(200)` null | |
| `Description` | `varchar(1000)` null | |
| `FileName` | `varchar(255)` | |
| `ContentType` | `varchar(200)` | |
| `SizeBytes` | `bigint` | check `> 0` |
| `StorageKey` | `varchar(300)` | unique |
| `ScanStatus` | `integer` | |
| `UploadedById` | `uuid` | FK → `AspNetUsers.Id`, `Restrict` |
| `UploadedAt` | `timestamptz` | |
| `ScannedAt` | `timestamptz` null | |

Indexes:
- `(CourseId, UploadedAt)` for lists.
- `(ScanStatus, UploadedAt)` filtered on `ScanStatus = 1`, for the sweep of Pending files.

### `CourseFaqItems`

| Column | Type | Notes |
|--------|------|-------|
| `Id` | `uuid` PK | |
| `CourseId` | `uuid` | FK → `Courses.Id`, `Restrict` |
| `Question` | `varchar(300)` | |
| `Answer` | `varchar(4000)` | |
| `SortOrder` | `integer` | |
| `CreatedAt`, `UpdatedAt` | `timestamptz` | |

Index: `(CourseId, SortOrder)`. It isn't unique, so a reorder can rewrite every row in one save.

## Application interfaces

### `IFileStorage` (`Common/Interfaces`, research R1)

| Member | Notes |
|--------|-------|
| `Task PutAsync(string key, Stream content, string contentType, CancellationToken ct)` | Overwrites nothing in practice: keys are new IDs |
| `Task<Stream> OpenReadAsync(string key, CancellationToken ct)` | Throws `FileNotFoundException` when missing |
| `Task DeleteAsync(string key, CancellationToken ct)` | Missing object = success |
| `SignedUrl GetReadUrl(string key, string downloadFileName, string contentType, TimeSpan lifetime)` | `attachment` disposition (research R9) |

`SignedUrl(Uri Url, DateTimeOffset ExpiresAt)` is a record next to the interface.

### `IMalwareScanner` (`Common/Interfaces`, research R6)

`Task<ScanResult> ScanAsync(Stream content, CancellationToken ct)`. `ScanResult(bool IsClean, string?
Signature)`. It throws `MalwareScannerUnavailableException` when clamd can't be reached or times out.

### `IUnitOfWork.ExecuteInTransactionAsync` (MODIFIED, research R5)

`Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> work, CancellationToken ct)` runs
`work` in one database transaction, inside EF's execution strategy. It commits when `work` returns and
rolls back when it throws. Jobs scheduled inside are handed to Hangfire after the commit (015's
interceptor already waits for `TransactionCommitted`).

### `ICourseMaterialRepository` (`Courses/Interfaces`)

| Member | Notes |
|--------|-------|
| `AddAsync(material)` | |
| `GetByIdAsync(courseId, materialId)` | Tracked; null when missing or in another course |
| `ListAsync(courseId, bool cleanOnly)` | Newest first |
| `GetUsageBytesAsync(courseId)` | Sum over Pending and Clean; used for the unlocked pre-check and the staff usage bar |
| `ReserveQuotaAsync(courseId, sizeBytes, quotaBytes)` | Takes `pg_advisory_xact_lock` on the course ID, sums the usage again and returns whether `sizeBytes` still fits; must run inside `ExecuteInTransactionAsync` (research R5) |
| `ListPendingOlderThanAsync(DateTimeOffset before, int limit)` | For the sweep |
| `Remove(material)` | |

### `ICourseFaqRepository` (`Courses/Interfaces`)

`ListAsync(courseId)` (ordered by `SortOrder`, then `CreatedAt`), `GetByIdAsync(courseId, itemId)`,
`CountAsync(courseId)`, `GetMaxSortOrderAsync(courseId)`, `AddAsync(item)`, `Remove(item)`.

### `ICourseRepository.HasContentAsync` (MODIFIED behavior, research R12)

Also true when the course has any `CourseMaterials` or `CourseFaqItems` row.

## Jobs (015)

| Job (record, IDs only) | Scheduled by | Max attempts | Handler |
|------------------------|--------------|--------------|---------|
| `ScanCourseMaterialJob(Guid MaterialId)` | Upload; the sweep | 10 | Research R6 |
| `DeleteStoredFileJob(string StorageKey)` | Delete; Infected | 10 | `IFileStorage.DeleteAsync` |
| `RescanPendingMaterialsJob` (`IRecurringJob`, `materials.rescan-pending`, `*/10 * * * *`) | — | — | Schedules a scan for each Pending older than 10 minutes (at most 100 per run); logs an error for each older than 24 hours |

The storage key isn't personal data, so it can be stored in a job payload (015's `IJob` rule).

## Settings

| Section | Keys | Defaults |
|---------|------|----------|
| `Storage` | `Provider`, `CourseQuotaBytes`, `CreateBucketOnStartup` | —, `1073741824`, `false` (`true` in `appsettings.Development.json`) |
| `Storage:S3` | `ServiceUrl`, `PublicServiceUrl`, `Region`, `Bucket`, `AccessKey`, `SecretKey`, `ForcePathStyle` | local: `http://localhost:9000`, bucket `course-files`, `ForcePathStyle = true` |
| `Storage:AzureBlob` | `ConnectionString`, `Container` | |
| `ClamAv` | `Host`, `Port`, `TimeoutSeconds` | `localhost`, `3310`, `60` |

The maximum file size (25 MB) and the download lifetime (5 minutes) are constants in
`MaterialOptions`, not settings: the spec fixes them.

## API DTOs

See [contracts/materials-api.md](./contracts/materials-api.md) and
[contracts/faq-api.md](./contracts/faq-api.md).

## Frontend types

### `features/materials/types.ts`

```ts
type ScanStatus = 'Pending' | 'Clean' | 'Infected'

interface CourseMaterial {
    id: string
    title: string | null
    description: string | null
    fileName: string
    contentType: string
    sizeBytes: number
    scanStatus: ScanStatus      // students only ever get 'Clean'
    uploadedAt: string          // ISO UTC
}

interface StorageUsage { usedBytes: number; quotaBytes: number }

interface GetMaterialsResponse {
    materials: CourseMaterial[]
    usage: StorageUsage | null  // null for students
}

interface MaterialDownload { url: string; expiresAt: string }
```

### Upload queue item (`use-upload-queue.ts`, client only)

| Field | Type | Rules |
|-------|------|-------|
| `id` | `string` | Local ID |
| `file` | `File` | |
| `state` | `'queued' \| 'uploading' \| 'done' \| 'failed' \| 'cancelled'` | At most 2 `uploading` at a time |
| `progress` | `number` | 0–1 |
| `error` | `string \| null` | A translation key: `materials.errors.{tooLarge,type,content,quota,archived,network}` |

### `features/faq/types.ts`

```ts
interface FaqItem { id: string; question: string; answer: string; sortOrder: number; updatedAt: string }
interface GetFaqResponse { items: FaqItem[] }
```
