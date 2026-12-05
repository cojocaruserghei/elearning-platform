# Quickstart: Course Invitations

**Feature**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Contract**: [contracts/course-invitations-api.md](./contracts/course-invitations-api.md)

A run guide that proves the feature works end to end. Use test accounts from your user secrets or
seed data, and never paste credentials or tokens into the spec or logs.

## 1. Prerequisites

- Docker running PostgreSQL, Redis and LiveKit from `compose.yaml`
- The `AddCourseInvitations` migration applied: `dotnet ef database update --project
  src/EducationPlatform.Infrastructure --startup-project src/EducationPlatform.Api`
- Test accounts:
  - Teacher A, who owns Published course P with one Scheduled session that hasn't started
  - Teacher B
  - an Admin
  - Students S1, S2 and S3, with S3 already Active in P
  - an email address with no account, E

## 2. Automated checks

From the repository root:

```powershell
dotnet format EducationPlatform.slnx --verify-no-changes
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj
```

From `frontend/education-platform-web`:

```powershell
npm run lint
npm run build
npm run test
```

Expected: everything passes. The integration tests include SC-003: no use after start, unpublish or
archive.

## 3. Student search (FR-014)

1. As Teacher A, `GET /api/students?search=ab` → 400. With part of S1's name → S1 is listed with `id`,
   `displayName` and `avatarUrl: null`, and no email.
2. Search with part of S1's email → not found. Search with S1's full email → found.
3. Teachers, Admins and deactivated Students don't appear. As a Student → 403.

## 4. Invite students (US1)

1. As Teacher A, open P → Invitations tab → Invite. Pick S1 and S3 and send.
2. Expected: S1 is `invited` with a link, and S3 is `alreadyEnrolled`.
3. Send S1 again → `alreadyInvited`.
4. As Admin, `POST /api/courses/{P}/invitations` → 403. As Teacher B → 403. As Admin, the Invitations
   tab isn't shown.
5. On a Draft course → 409 "Course is not published."

## 5. Invite by email (US2)

1. Paste `E, E, not-an-email, <S2's email>, <Teacher B's email>` and send.
2. Expected:
   - E is `invited` once
   - `not-an-email` is `invalidEmail`
   - S2's email is `invited`, as a student invitation
   - Teacher B's email is `notAStudent`
3. Copy E's link and open it in a private window → the banner "You were invited by Teacher A" shows.
4. Register with E from the banner and enroll → Active. The invitation shows Accepted in the tab.
5. Open another email invitation's link while logged in as S1 and enroll → 403 "This invitation is for
   another email address."

## 6. Accept and decline (US3)

1. As S1, open "My invitations": P is listed with Teacher A and the date sent. The sidebar shows the
   count.
2. "View course" → Enroll (no token in the URL) → Active, and the invitation is Accepted.
3. As S2, decline P's invitation → it's gone. As Teacher A, invite S2 again → `declined`.
4. **Removal block**: remove S1 from P (Students tab), invite S1 again, and S1 enrolls → Active, and
   the block is cleared in the same save.

## 7. Revoke and expiry (US4, FR-012, SC-003)

1. Revoke a Pending invitation → status Revoked. Its link's banner says "no longer valid", and enroll
   with it gives 409.
2. Create two Pending invitations, unpublish P → both Revoked. Publish P again → they stay Revoked.
3. Create a Pending invitation and start P's session → it's Expired. The Invitations tab now shows the
   closed state, and `POST …/invitations` → 409 "Course has already started."

## 8. Limits and races

1. Send 51 recipients → 400.
2. With a test-only lower limit, or 200 invitations already created today, the next send → 429 with
   `remainingToday`.
3. Send the same student from two tabs at once → one gets `invited`; the other gets 409 "Invitations
   changed while sending", and on retry gets `alreadyInvited`.
4. Call `GET /api/invitations/{random}` 31 times in a minute → 404s, then 429.

## 9. Language and timing

1. In ro and ru, repeat an invite with mixed outcomes, a 409 and a 429: every label, outcome and error
   is translated.
2. SC-001: invite 20 students in one action in under a minute.
3. SC-002 (link part only, until 009): from opening E's copied link to an Active enrollment, including
   registration, in under 3 minutes.
