# Quickstart: Course Materials and FAQ

**Feature**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Contracts**: [contracts/](./contracts/)

How to prove 012 works once it's built. Details of each endpoint and screen are in the contracts; this
guide only lists the checks.

## Prerequisites

1. Local services, including the two new ones:

   ```powershell
   docker compose up -d postgres redis mailpit rustfs clamav
   ```

   ClamAV downloads its signatures on first start (a few minutes, about 1.5 GB of memory). Wait until
   `docker compose ps clamav` reports `healthy`.
2. User secrets or `appsettings.Development.json` with `Storage:Provider = S3`, the `Storage:S3:*`
   values for local RustFS (see `.env.example` and `docs/`) and `ClamAv:Host = localhost`.
3. The migration `AddCourseMaterialsAndFaq` applied. The API doesn't migrate at startup, so run:

   ```powershell
   dotnet ef database update --project src/EducationPlatform.Infrastructure --startup-project src/EducationPlatform.Api
   ```
4. A course you teach, with one student holding an Active enrollment, and a second user who isn't
   enrolled.

## Automated gates

```powershell
dotnet format EducationPlatform.slnx --verify-no-changes
```

```powershell
dotnet build EducationPlatform.slnx
```

```powershell
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
```

```powershell
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
```

```powershell
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj
```

The integration tests start RustFS and Azurite with Testcontainers. Tests marked `RequiresClamAv` scan
the EICAR test string and need the ClamAV container; skip them with
`--filter "Category!=RequiresClamAv"` when it isn't running.

From `frontend/education-platform-web`:

```powershell
npm run lint
```

```powershell
npm run build
```

```powershell
npm test
```

## Manual scenarios

| # | Story | Steps | Expected |
|---|-------|-------|----------|
| 1 | US1 | As the teacher, open Manage → Materials and drop a PDF and a PNG | Two progress rows; both appear with "Scanning", then turn Clean within 2 minutes (SC-001) |
| 2 | US1 | Drop a 30 MB file and a `.exe` renamed to `.pdf` | The first is refused before upload (`tooLarge`); the second gets `content` from the server |
| 3 | US1 | Upload the EICAR test file renamed to `eicar.pdf` | Refused as `content`: the type check runs before the scan. The Infected path (row shown as Rejected, `MaterialRejected` to the uploader, object deleted) is covered by the `RequiresClamAv` integration test, which scans EICAR directly |
| 4 | US1 | Stop the `clamav` container, upload a file, start it again | The file stays "Scanning" while ClamAV is down and turns Clean after it's back (retry or the 10-minute sweep) |
| 5 | US1 | Set `Storage:CourseQuotaBytes` low (for example 5 MB) and upload past it | 409 shown as `quota` with the remaining space; no object left in RustFS for the refused file |
| 6 | US2 | As the student, open the course | Materials section lists only Clean files; Download saves the file with its original name |
| 7 | US2 | As the student, call `POST …/materials` and `DELETE …/materials/{id}` | 403 |
| 8 | US2 | As the non-enrolled user, call `GET …/materials` and `GET …/faq` | 404 |
| 9 | US3 | As the teacher, delete a material | The row disappears; the object is gone from the RustFS console (`http://localhost:9001/rustfs/console/`) shortly after |
| 10 | US4 | Add three FAQ entries, edit one, move the last one up | Order is kept after reload; the student sees the accordion and gets `FaqUpdated` for the add and edit only |
| 11 | FR-009 | Archive the course | Reading still works; every change returns 409 and the UI hides change actions |
| 12 | Notifications | Upload three files within a minute | The student gets one combined `MaterialAdded` notification and email (Mailpit) |
| 13 | i18n | Switch to ro and ru | All new texts are translated; sizes use the language's number format |

Check the API log during the scenarios: no file names, signed URLs or signature names at Information
level in request logs (research R14).
