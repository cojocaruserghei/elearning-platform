# Quickstart: Course Cover Image (019)

Validation guide. The contracts are in [contracts/](contracts/), the data rules in
[data-model.md](data-model.md).

## Prerequisites

- Services running: `docker compose up -d` (Postgres, Redis, RustFS, ClamAV, Mailpit).
- Migration applied (`AddCourseCover`); API and web app running (`http://localhost:5173`).
- Teacher **T1** with Published course **A** and Draft course **B**; Teacher **T2**; Student **S1**
  enrolled in A; an Admin.
- Test pictures:
  - a 1920 × 1080 JPEG and a 3000 × 1000 PNG;
  - a 600 × 400 picture (too small) and a 6 MB picture (too large);
  - a text file renamed `.jpg`;
  - the EICAR test file renamed `.png`;
  - a phone photo with EXIF orientation and GPS data.

## S1. Set, replace and remove (US1)

1. As T1, open course A. The banner area shows the placeholder (A's initials on a colour).
2. Choose the 1920 × 1080 JPEG. The framing dialog opens with the frame centred. Drag, zoom and save.
   "Checking picture…" shows, then the banner shows exactly the framed area, within 1 minute.
3. Choose the 3000 × 1000 PNG. The frame stays 16:9. Move it with the arrow keys and save. The old cover
   stays until the new one replaces it.
4. Remove the cover and confirm. The placeholder returns.
5. Refused before upload: the 600 × 400 picture ("at least 640 × 360"), the 6 MB picture ("up to 5 MB")
   and the renamed text file ("JPEG, PNG or WebP").
6. EICAR as `.png`: it uploads, then "This file was rejected" shows and the current cover stays.
7. The phone photo: the cover is upright, and a downloaded copy has no GPS data
   (`exiftool card.webp` shows none).
8. Draft course B: set a cover. Archive A, then change A's cover. Both work.

## S2. Covers in lists (US2)

1. Signed out, open `/catalog`. A's card shows its cover above the title; a course without a cover shows
   its placeholder. Every card's image area has the same shape.
2. As S1, open "My courses" and as the Admin the course list: the same covers show.
3. Open `/catalog/{A}` and `/courses/{A}`: banners show.
4. Replace A's cover, then refresh the catalog. The new picture shows at once (new URL).
5. Copy the old public cover URL from the network tab and open it: 404. Unpublish A: its current public
   URL gives 404.
6. Block the cover request (DevTools request blocking) and reload: the placeholder shows, not a broken
   image.
7. Open the catalog with 20 courses with covers on a throttled "Fast 4G" profile: the titles show at once
   and all covers within 3 seconds (SC-004).

## S3. Access (US3)

1. As T2, `PUT /api/courses/{A}/cover` → 403. As S1 → 403.
2. As the Admin, remove A's cover → 204, and the catalog shows the placeholder.
3. The public route as anonymous for Draft course B's cover ID → 404.
4. Delete Draft course B (without sessions or enrollments): its `courses/{B}/covers/` folder is gone
   from RustFS within a minute.

## S4. API checks

- `PUT` with `cropWidth=1000&cropHeight=1000` → 400 `InvalidCrop`.
- `PUT` with a 6 MB body → 413.
- `GET /api/public/course-covers/{A}/{coverId}/card` → 200 `image/webp`,
  `Cache-Control: public, max-age=86400, immutable`.
- 700 requests to the public route in one minute from one IP → 429 after 600.

## S5. Quality gates

```powershell
dotnet format EducationPlatform.slnx --verify-no-changes
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
```

From `frontend/education-platform-web`:

```powershell
npm run lint
npm run build
npm test
```
