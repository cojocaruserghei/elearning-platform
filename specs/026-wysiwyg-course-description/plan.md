# Implementation Plan: WYSIWYG Markdown Editor for Course Descriptions, Sessions and FAQ

**Branch**: `026-wysiwyg-course-description` | **Date**: 2026-12-09 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/026-wysiwyg-course-description/spec.md`

## Summary

Replace the shared `MarkdownEditor` (a Markdown textarea with Write/Preview tabs, used by the course, session and
FAQ forms) with an editor that shows formatting as you type and still saves Markdown. It is built on Milkdown 7,
which reads and writes Markdown with remark, the same parser the pages use to display it (research R1). The editor
offers exactly the formats the pages display (R2), opens text it can't show in a Markdown view (R3), never changes
text the user did not edit (R4), and turns pasted Markdown into formatting with an undo back to the pasted
characters (R5). The component keeps its props, so the forms, validation and API do not change. Frontend only.

## Technical Context

**Language/Version**: TypeScript 6 (frontend only)

**Primary Dependencies**: React 19, Vite 8, Tailwind 4, i18next, `react-markdown` 10 (display, unchanged).
**New**: `@milkdown/kit` 7.24 and `@milkdown/react` 7.24 (the editor, research R1); `unified` 11 and
`remark-parse` 11 as direct dependencies (already installed through `react-markdown`; used by
`findUnsupportedMarkdown`, R3).

**Storage**: unchanged. Course descriptions, session descriptions and FAQ answers stay Markdown (data-model.md).

**Testing**: Vitest + Testing Library + jsdom (research R9); manual quickstart for typing, paste, keyboard and
screen reader.

**Target Platform**: browser SPA (desktop and mobile browsers the app supports)

**Project Type**: Web application (Clean Architecture backend + React SPA)

**Layers touched**: Web only

**Schema change**: No

**Performance Goals**: typing shows each character within 50 ms near the 4,000-character limit (SC-005); the editor
is lazy-loaded, so pages for students download nothing new.

**Constraints**: the saved Markdown must display the same through `MarkdownContent` (FR-003, SC-004); unedited text
must be reported unchanged (FR-004, R4); links limited to http, https and mailto (FR-007).

**Scale/Scope**: three forms (course, session, FAQ item), one shared component; texts of at most 4,000 characters.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- [x] **I. Layers**: no backend change.
- [x] **II. Domain**: no change.
- [x] **III. Use cases**: no change; the existing validators keep the 4,000-character limits.
- [x] **IV. Endpoints**: no change; the API contract stays Markdown strings.
- [x] **V. Persistence**: no change, no migration.
- [x] **VI. Tests**: Vitest tests for the new pure functions, the component's views and a Markdown round trip
  (research R9). No backend code, so no new xUnit tests.
- [x] **VII. Frontend**: shared UI in `src/components/ui/`, shared helpers in `src/lib/markdown/`, kebab-case
  helper files, PascalCase components; all new text in en, ro and ru; no new HTTP calls.
- [x] **VIII. Realtime**: not touched.
- [x] **Quality gates**: `npm run lint`, `npm run build`, `npm test`; the .NET gates are unaffected.

**Post-design re-check (after Phase 1)**: still passes. The design adds two runtime packages to the frontend, each
justified in research R1 and R3; the editor is lazy-loaded so it does not grow the pages students load.

## Project Structure

### Documentation (this feature)

```text
specs/026-wysiwyg-course-description/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/markdown-editor.md
└── tasks.md             # /speckit-tasks
```

### Source Code (repository root)

```text
frontend/education-platform-web/
├── package.json                                         # MODIFIED: @milkdown/kit, @milkdown/react, unified, remark-parse
└── src/
    ├── components/ui/
    │   ├── MarkdownEditor.tsx                           # MODIFIED: Formatted/Markdown views, note, warning, lazy editor
    │   ├── MarkdownEditor.test.tsx                      # NEW
    │   ├── MarkdownContent.tsx                          # MODIFIED: uses lib/markdown/safe-url
    │   └── rich-markdown/
    │       ├── RichMarkdownEditor.tsx                   # NEW: Milkdown editor (schema of research R2, R4, R5)
    │       ├── MarkdownToolbar.tsx                      # NEW: toolbar (research R2, R8)
    │       ├── LinkDialog.tsx                           # NEW: add/edit/remove link (research R6)
    │       ├── markdown-paste.ts                        # NEW: two-step paste (research R5)
    │       └── RichMarkdownEditor.test.tsx              # NEW: headless round trip (research R9)
    ├── lib/markdown/
    │   ├── markdown-support.ts                          # NEW: findUnsupportedMarkdown (research R3)
    │   ├── markdown-support.test.ts                     # NEW
    │   ├── reported-value.ts                            # NEW: the baseline rule (research R4)
    │   ├── reported-value.test.ts                       # NEW
    │   ├── safe-url.ts                                  # NEW: moved from MarkdownContent (research R6)
    │   └── safe-url.test.ts                             # NEW
    └── i18n/locales/{en,ro,ru}/translation.json         # MODIFIED: editor.* keys (contract)
```

The three forms (`features/courses/components/CourseForm.tsx`,
`features/course-sessions/components/SessionForm.tsx`, `features/faq/components/FaqItemForm.tsx`) keep using
`MarkdownEditor` with the same props and need no change.

**Structure Decision**: one shared component in `src/components/ui/`, since three features use it; pure helpers in
`src/lib/markdown/`, testable without a DOM.

## Complexity Tracking

No constitution exceptions.
