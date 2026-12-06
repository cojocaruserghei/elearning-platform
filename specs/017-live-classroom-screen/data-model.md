# Data Model: Live Classroom Screen (017)

## ClassroomMessage (EXTENSION)

| Field | Type | Rules |
|-------|------|-------|
| `Id` | `Guid` | Unchanged |
| `ClassroomId` | `Guid` | Unchanged |
| `SenderId` | `Guid` | Unchanged |
| `SenderDisplayName` | `string` | Unchanged |
| `Content` | `string` | CHANGED: may be empty when `SharedMaterialId` is set; otherwise 1–2,000 characters after trimming (unchanged limit) |
| `SharedMaterialId` | `Guid?` | NEW. FK to `CourseMaterial.Id`, `ON DELETE SET NULL`; indexed. The material must belong to the classroom's course (checked by the use case) |
| `SentAt` | `DateTimeOffset` | Unchanged |

**Invariant**: a message has non-empty `Content`, a `SharedMaterialId`, or both. `ClassroomMessage.Create`
throws `ArgumentException` when neither is given.

**Migration**: `AddClassroomMessageSharedMaterial`: adds the nullable column, the FK with `SET NULL` and an
index on `shared_material_id`. Existing rows keep `NULL`.

## NotificationType (EXTENSION)

| Value | Name | Channel | Payload |
|-------|------|---------|---------|
| 10 | `SessionStarted` | In-app only | `{ courseId, courseTitle, sessionId, sessionTitle, classroomId }` |

Stored as int, so no migration. Dedup key `session-started:<sessionId>` (one per student per session).

## SharedMaterialCard (read model, `Application/LiveClassrooms/DTO`)

| Field | Type | Source |
|-------|------|--------|
| `Id` | `Guid` | `CourseMaterial.Id` |
| `FileName` | `string` | `CourseMaterial.FileName` |
| `ContentType` | `string` | `CourseMaterial.ContentType` |
| `SizeBytes` | `long` | `CourseMaterial.SizeBytes` |
| `ScanStatus` | `string` | `CourseMaterial.ScanStatus` (`Pending`, `Clean`, `Rejected`) |

`ClassroomChatMessage` gains `SharedMaterial: SharedMaterialCard?` (null when none or deleted).

## Course session list item (EXTENSION of the API read model)

| Field | Type | Rule |
|-------|------|------|
| `ClassroomId` | `Guid?` | The session's classroom, set once the session has been started (open or closed) |
| `HasChat` | `bool` | True when the session's classroom has at least one message |

## Existing state used without change

- `CourseSession` Live/Completed, `LiveClassroom` Open/Closed (Join and View chat visibility, BR-001).
- `CourseMaterial.ScanStatus` Pending → Clean or Rejected (BR-002).
- Redis classroom presence, hands, grants and blocks (004).
- `Enrollment.Status` Active (access; withdrawal now evicts).

## State transitions

No new states. Effects added to existing transitions:

| Transition | New effect |
|------------|-----------|
| `CourseSession` Scheduled → Live (start) | `SessionStarted` notification to Active enrollments |
| `CourseMaterial` Pending → Clean/Rejected (scan) | `SharedMaterialUpdated` to Open classrooms sharing it |
| `Enrollment` Active → Withdrawn/Removed | Eviction from Open classrooms of the course |
