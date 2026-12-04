# Quickstart: Validate Background Jobs

**Feature**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md)

Use this guide to show that the job mechanism works end to end. It references the
[data model](./data-model.md) and [contracts](./contracts/job-scheduler.md) instead of repeating them.

## Prerequisites

- Docker running (PostgreSQL, Redis and LiveKit from `compose.yaml`; Testcontainers for integration tests).
- .NET SDK per `global.json`.
- User secrets set for `education-platform-db` and `redis` (see `docs/`).

## 1. Build and run the automated checks

From the repository root:

```powershell
dotnet build EducationPlatform.slnx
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

**Expected**: all pass. The integration tests cover restart survival (SC-001), two servers (SC-002),
no hand-over on a failed save (SC-003) and recovery after the invisibility timeout. No EF migration is
needed: Hangfire creates the `hangfire` schema on the first start.

## 2. Delayed job survives a restart (SC-001)

1. `docker compose up -d`, then start the API (`dotnet run --project src/EducationPlatform.Api`).
2. Open `http://localhost:<api-port>/hangfire` (Development only). The **Servers** page shows one server.
3. As a seeded teacher, start a session in its start window and complete it (003 endpoints).
4. **Scheduled Jobs** shows `JobDispatcher<DeleteClassroomRoomJob>` due about 5 minutes after completion.
5. Stop the API within those 5 minutes, then start it again.
6. **Expected**: within 30 seconds after the due time the job is in **Succeeded**, the LiveKit room
   `classroom-{id:N}` no longer exists (LiveKit `ListRooms`), and the classroom's Redis presence keys
   are gone.

## 3. Two instances, one run each (SC-002)

1. Start two API instances on different ports (for example `--urls http://localhost:5080` and
   `--urls http://localhost:5081`) against the same database and Redis. The dashboard's **Servers**
   page shows two servers.
2. Temporarily add `"Recurring": { "jobs.cleanup-failed": "* * * * *" }` to the `Jobs` section of
   `appsettings.Development.json` (contracts/configuration.md), restart both instances and wait two
   minutes. Remove the override afterwards.
3. **Expected**: **Recurring Jobs** shows one `jobs.cleanup-failed`, and **Succeeded** shows one run
   per minute, not two. The **Server** column shows which instance ran each one.

## 4. Retries and failure (FR-004)

1. Stop the LiveKit container, then complete another session and wait 5 minutes.
2. **Expected**: the job moves between **Scheduled** and **Processing** with growing delays, the retry
   count rising. After 5 attempts it is in **Failed**, and an Error log names the job type and Hangfire
   job ID without the payload.
3. Start LiveKit again and press **Requeue** on the failed job in the dashboard: it succeeds.

## 5. Failed save hands over nothing (SC-003)

Covered by the integration test only: a use case schedules a job, its save throws a unique violation,
and the `hangfire` schema has no new job.

## 6. Telemetry (FR-007)

In the Aspire dashboard, traces show `job.run` spans with `job.type`, `job.id`, `job.attempt` and
`job.outcome`, and the `EducationPlatform.Jobs` meter shows `jobs.succeeded` and `jobs.failed`.

## Done when

- Sections 1–4 behave as expected.
- `dotnet format EducationPlatform.slnx --verify-no-changes` passes.
- `dotnet ef migrations add Check --project src/EducationPlatform.Infrastructure --startup-project src/EducationPlatform.Api`
  would produce an empty migration (delete it afterwards): EF doesn't see the `hangfire` schema.
