# Quickstart: Validate Background Jobs

**Feature**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md)

Use this guide to show that the job mechanism works end to end. It references the
[data model](./data-model.md) and [contracts](./contracts/job-scheduler.md) instead of repeating them.

## Prerequisites

- Docker running (PostgreSQL, Redis and LiveKit from `compose.yaml`; Testcontainers for integration tests).
- .NET SDK per `global.json`.
- User secrets set for `education-platform-db` and `redis` (see `docs/`).

## 1. Build, migrate, run the automated checks

From the repository root:

```powershell
dotnet build EducationPlatform.slnx
```

```powershell
dotnet ef database update --project src/EducationPlatform.Infrastructure --startup-project src/EducationPlatform.Api
```

```powershell
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
```

```powershell
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj
```

```powershell
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
```

**Expected**: all pass. The integration tests cover the claim query, dedup index, lease expiry and
two concurrent workers (SC-002).

## 2. Delayed job survives a restart (SC-001)

1. `docker compose up -d`, then start the API (`dotnet run --project src/EducationPlatform.Api`).
2. As a seeded teacher, start a session in its start window and complete it (003 endpoints).
3. In PostgreSQL, a `ScheduledJobs` row with `Type = 'classroom.delete-room'`, `Status = Pending` and
   `RunAt` about 5 minutes after the completion time exists.
4. Stop the API within those 5 minutes, then start it again.
5. **Expected**: within 30 seconds after `RunAt`, the row is `Succeeded`, the LiveKit room
   `classroom-{id:N}` no longer exists (LiveKit `ListRooms`), and the classroom's Redis presence keys
   are gone.

## 3. Two instances, one run each (SC-002)

1. Start two API instances on different ports (for example `--urls http://localhost:5080` and
   `--urls http://localhost:5081`) against the same database and Redis.
2. Wait for one `jobs.cleanup` occurrence (or temporarily set its cron to every minute in
   `appsettings.Development.json`).
3. **Expected**: exactly one `ScheduledJobs` row per occurrence (`DedupKey` like
   `recurring:jobs.cleanup:…`), with `ClaimedBy` showing which instance ran it. No duplicates.

## 4. Retries and failure (FR-004)

1. Stop the LiveKit container, then complete another session and wait 5 minutes.
2. **Expected**: the job is retried with growing delays (`Attempts` rises, `RunAt` moves forward,
   `LastError` set). After `MaxAttempts` (5) it is `Failed`, and an Error log names the job type and
   ID without the payload.
3. Start LiveKit again; already-failed jobs stay `Failed`.

## 5. Telemetry (FR-007)

In the Aspire dashboard, traces show `job.run` spans with `job.type`, `job.attempt` and outcome, and
the `EducationPlatform.Jobs` meter shows succeeded and failed counts.

## Done when

- Sections 1–4 behave as expected.
- `dotnet format EducationPlatform.slnx --verify-no-changes` passes.
