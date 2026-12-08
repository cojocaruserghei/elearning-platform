# Implementation Plan: Landing Page

**Branch**: `024-landing-page` | **Date**: 2026-12-08 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/024-landing-page/spec.md`

## Summary

Signed-out visitors who open the main address get a landing page instead of the sign-in form. It shows the
headline "Live online courses with real teachers", the first 6 courses of the public catalog, a course search,
three "how it works" steps and "Create a free account" / "Browse all courses" actions. Signed-in users still get
their dashboard at `/`.

This is a frontend-only feature:
- A `HomeRoute` at `/` picks the landing page or the dashboard from the stored access token, as the catalog's
  layout switch already does.
- The course cards reuse the catalog list request (`page=1`, `pageSize=6`, default order) and the catalog card.
- "Create a free account" sends the user to sign-up with `returnTo=/catalog`, so a new student lands on the
  catalog. Sign-out now ends on `/`.

There is no API, schema or backend change. Details: [research.md](research.md).

## Technical Context

**Language/Version**: TypeScript 6 (frontend only)

**Primary Dependencies**: React 19, Vite 8, Tailwind 4, TanStack
Query 5, React Router 7, i18next. **No new package.**

**Storage**: none new; the browser's existing access token in `localStorage` decides "signed in".

**Testing**: Vitest + Testing Library for the landing page, the `/` switch, the guest layout and sign-out.

**Target Platform**: browser SPA

**Project Type**: Web application (Clean Architecture backend + React SPA)

**Layers touched**: Web only

**Schema change**: No

**Performance Goals**: landing page with its cards readable within 2 seconds (SC-002); one API request of 6 items;
the page ships in the main bundle.

**Constraints**:
- Published courses only, and no data beyond the public catalog (FR-008), guaranteed by reusing the 006 API.
- Signed-in users keep their dashboard at `/` (SC-006); every other route guard is unchanged.
- Fixed text in en, ro and ru (clarification 3).

**Scale/Scope**: one page, one route switch, two small changes to shared code (`GuestLayout`, `useLogout`).

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- [x] **I. Layers**: no backend change.
- [x] **II. Domain**: no entity change.
- [x] **III. Use cases**: none added; the page reads the existing catalog query.
- [x] **IV. Endpoints**: none added or changed.
- [x] **V. Persistence**: no schema change.
- [x] **VI. Tests**: Vitest tests for `LandingPage`, `HomeRoute`, `GuestLayout` and `useLogout` (research R11). No
  backend code changes, so no backend tests are needed.
- [x] **VII. Frontend**:
  - The page is `src/pages/LandingPage.tsx`, its sections are in `src/features/landing/components/`, and the
    switch is `src/components/layout/HomeRoute.tsx`.
  - Course data comes through the existing `useCatalogCourses` TanStack Query hook over `api-client`.
  - `/` keeps `ProtectedRoute` for signed-in users. Every string is in en, ro and ru.
- [x] **VIII. Realtime**: not touched.
- [x] **Quality gates**: `npm run lint`, `npm run build`, `npm test`. The backend gates are unaffected.

**Result**: passes with no exception. Re-checked after Phase 1: unchanged.

## Project Structure

### Documentation (this feature)

```text
specs/024-landing-page/
├── spec.md
├── plan.md                 # This file
├── research.md             # R1–R13
├── data-model.md           # read model, front-end state, navigation targets
├── quickstart.md           # S1–S6
├── contracts/
│   └── ui.md               # route, layout changes, sections, keys, accessibility
├── checklists/requirements.md
└── tasks.md                # /speckit-tasks
```

### Source Code (repository root)

```text
frontend/education-platform-web/
├── index.html                                          # MODIFIED: title "Education Platform" + description
└── src/
    ├── App.tsx                                         # MODIFIED: route "/" → HomeRoute, before "/*"; inner "/" removed
    ├── pages/
    │   ├── LandingPage.tsx                             # NEW: sections; tab title and description via use-document-metadata
    │   └── LandingPage.test.tsx                        # NEW
    ├── lib/use-document-metadata.ts                    # NEW: sets and restores the tab title and description
    ├── features/landing/landing-links.ts               # NEW: the sign-up path that returns to the catalog
    ├── features/landing/components/
    │   ├── LandingHero.tsx                             # NEW: headline, actions, search form
    │   ├── LandingCourses.tsx                          # NEW: 6 catalog cards, loading/empty/error
    │   ├── LandingSteps.tsx                            # NEW: "how it works" and the closing call
    │   └── LandingFooter.tsx                           # NEW: footer, passed to GuestLayout's footer slot
    ├── components/layout/
    │   ├── HomeRoute.tsx                               # NEW: landing page or dashboard at "/"
    │   ├── HomeRoute.test.tsx                          # NEW
    │   ├── GuestLayout.tsx                             # MODIFIED: signUpReturnTo, fullWidth, footer props; logo → "/"
    │   └── GuestLayout.test.tsx                        # NEW
    ├── features/auth/hooks/
    │   ├── use-logout.ts                               # MODIFIED: navigate("/") instead of "/login"
    │   └── use-logout.test.ts                          # NEW
    └── i18n/locales/{en,ro,ru}/translation.json        # MODIFIED: landing.*
```

**Structure Decision**: Frontend agent only (AGENTS.md). Backend and Platform have no work. The catalog API
contract (006/020) is used as it is.

## Complexity Tracking

No constitution exceptions.
