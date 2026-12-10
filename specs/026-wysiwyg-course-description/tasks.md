---

description: "Task list for 026 WYSIWYG Markdown Editor"
---

# Tasks: WYSIWYG Markdown Editor for Course Descriptions, Sessions and FAQ

**Input**: Design documents from `/specs/026-wysiwyg-course-description/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/markdown-editor.md, quickstart.md

**Tests**: Included. Research R9 lists Vitest tests for the pure helpers, the component's views and a Markdown
round trip; typing, paste, keyboard and screen-reader checks are manual (quickstart).

**Organization**: Tasks are grouped by user story. Frontend only (Frontend agent, `frontend/education-platform-web/`);
no backend task. All three forms use one shared `MarkdownEditor`, so US1 already brings the editor to the session
and FAQ forms; US3 checks them.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (US1, US2, US3, US4)

## Path Conventions (EducationPlatform)

| Area | Path |
|------|------|
| Shared editor | `frontend/education-platform-web/src/components/ui/` |
| Formatted editor parts | `frontend/education-platform-web/src/components/ui/rich-markdown/` |
| Markdown helpers | `frontend/education-platform-web/src/lib/markdown/` |
| Translations | `frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json` |
| Forms (unchanged) | `features/courses/components/CourseForm.tsx`, `features/course-sessions/components/SessionForm.tsx`, `features/faq/components/FaqItemForm.tsx` |

---

## Phase 1: Setup

**Purpose**: packages and text.

- [X] T001 Add `@milkdown/kit` 7.24, `@milkdown/react` 7.24, `unified` 11 and `remark-parse` 11 to `frontend/education-platform-web/package.json` with `npm install` (research R1, R3); check `npm run build` still passes
- [X] T002 [P] Add the `editor.*` keys of contracts/markdown-editor.md to `frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json` (CRLF, 2-space indent) update the text of the existing `editor.markdownHint` to the contract's, and remove `editor.write`, `editor.preview`, `editor.nothingToPreview`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: shared helpers and the two-view shell every story builds on.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete.

- [X] T003 [P] Write `frontend/education-platform-web/src/lib/markdown/safe-url.test.ts`: http, https, mailto and relative URLs kept; `javascript:`, `data:` and malformed URLs refused; `www.example.com` normalized to `https://www.example.com` (research R6)
- [X] T004 Create `frontend/education-platform-web/src/lib/markdown/safe-url.ts` by moving `safeUrl` out of `src/components/ui/MarkdownContent.tsx` (which then imports it) and adding `normalizeLinkInput` for the link dialog; `MarkdownContent.test.tsx` keeps passing
- [X] T005 [P] Write `frontend/education-platform-web/src/lib/markdown/reported-value.test.ts`: the original value is reported while the editor's Markdown equals the baseline, the new Markdown otherwise, including after an edit is undone (data-model.md EditorState.baseline, EditorState.reportedValue)
- [X] T006 Create `frontend/education-platform-web/src/lib/markdown/reported-value.ts` implementing data-model.md EditorState.baseline and EditorState.reportedValue (research R4)
- [X] T007 Restructure `frontend/education-platform-web/src/components/ui/MarkdownEditor.tsx` with unchanged props: a "Formatted" / "Markdown" switch (data-model.md EditorState.view, `aria-pressed`), the Markdown view as today's textarea, the formatted view as a `React.lazy` import of `rich-markdown/RichMarkdownEditor` inside `Suspense` (fallback: the textarea, disabled; if the editor code fails to load, switch to the Markdown view with a short translated note `editor.loadFailed` so the form stays usable), and the counter counting the reported Markdown against `limit` (data-model.md Course.Description, CourseSession.Description, CourseFaqItem.Answer)

**Checkpoint**: helpers tested; the editor still works as a Markdown textarea.

---

## Phase 3: User Story 1 - Format a new course's description as you type (Priority: P1) 🎯 MVP

**Goal**: a formatted editor with toolbar and shortcuts that saves Markdown the pages display the same.

**Independent Test**: quickstart S1, S2, S6 and S7: write a formatted description with the toolbar only, save, compare
the course page and cards; repeat by keyboard; paste; limits and links.

### Tests for User Story 1

> Write these first and make sure they fail before the implementation.

- [X] T008 [P] [US1] Write `frontend/education-platform-web/src/components/ui/rich-markdown/RichMarkdownEditor.test.tsx`: in jsdom, load sample Markdown (`##`/`###`/`#` headings, nested lists, quotes, links, bold, italic, inline code) into a headless editor and check `MarkdownContent` renders the serialized output the same as the input; images, code blocks and tables are not in the schema; calling `pasteMarkdown(view, '**Week 1**')` from `markdown-paste.ts` gives bold, and one undo gives the pasted characters (research R5; a real paste event can't be fired in jsdom, so the real paste stays in quickstart S6)
- [X] T009 [P] [US1] Write `frontend/education-platform-web/src/components/ui/MarkdownEditor.test.tsx` with a stand-in for the lazy editor: formatted view by default, translated toolbar and view names in en/ro/ru, counter `n / limit` turning red over the limit, label, counter and error linked by `aria-labelledby`/`aria-describedby`

### Implementation for User Story 1

- [X] T010 [US1] Create `frontend/education-platform-web/src/components/ui/rich-markdown/RichMarkdownEditor.tsx`: Milkdown with the CommonMark preset trimmed to the schema of research R2 (no image, code block, horizontal rule or HTML nodes), history, the listener reporting data-model.md EditorState.reportedValue through `reported-value.ts`, `editor.placeholder`, `role="textbox"`/`aria-multiline` and the ARIA links of research R8, `disabled` and a minimum height from `rows`, and Tailwind styles matching `MarkdownContent`
- [X] T011 [P] [US1] Create `frontend/education-platform-web/src/components/ui/rich-markdown/MarkdownToolbar.tsx`: the nine buttons of research R2 with lucide icons, translated labels and `aria-pressed` for the active format, `role="toolbar"` with one tab stop and arrow-key movement, wrapping at 360 pixels; register the shortcuts of research R2 in `RichMarkdownEditor.tsx`
- [X] T012 [P] [US1] Create `frontend/education-platform-web/src/components/ui/rich-markdown/LinkDialog.tsx`: add, edit and remove a link with URL and text fields, refusing addresses `safe-url.ts` rejects with `editor.link.invalid`, Escape to close, focus back to the editor; open it from the toolbar and Ctrl/Cmd+K
- [X] T013 [US1] Create `frontend/education-platform-web/src/components/ui/rich-markdown/markdown-paste.ts` and use it in `RichMarkdownEditor.tsx`: HTML parsed by the schema (unknown formats dropped, text kept); plain Markdown inserted as text and converted in a second step that undoes on its own, exported as `pasteMarkdown(view, text)` for T008 (research R5)
- [X] T014 [US1] Check that `CourseForm.tsx` needs no change on both screens that use it: the new-course page (`src/pages/CreateCoursePage.tsx`, Teacher and Admin) and course details (`features/courses/components/CourseDetailsTab.tsx`, spec FR-012), where opening an existing course shows no "unsaved changes" warning; the dirty check, `beforeunload` warning and validation messages work with the new editor

**Checkpoint**: US1 works alone: quickstart S1, S2, S6, S7 pass for new courses (and the same editor already
appears on every form).

---

## Phase 4: User Story 2 - Edit an existing description in the same editor (Priority: P2)

**Goal**: existing text opens correctly, unedited text is never changed, and text the editor can't show opens as
Markdown.

**Independent Test**: quickstart S3: open a rich old description, no "unsaved changes" warning, save unchanged, the
page looks the same; a text with an image opens in the Markdown view with a note.

### Tests for User Story 2

- [X] T015 [P] [US2] Write `frontend/education-platform-web/src/lib/markdown/markdown-support.test.ts`: supported samples give an empty list; image, image reference, HTML, code block, horizontal rule, table, definition, link reference and footnote each give their type (data-model.md EditorState.unsupported)
- [X] T016 [P] [US2] Extend `MarkdownEditor.test.tsx`: a text with an image starts in the Markdown view with `editor.unsupportedNote`; switching to Formatted shows `editor.convertWarning`; Cancel keeps the Markdown view and text; Continue switches; opening a supported text and not editing calls `onChange` never or with the same value (data-model.md EditorState.view)

### Implementation for User Story 2

- [X] T017 [US2] Create `frontend/education-platform-web/src/lib/markdown/markdown-support.ts` with `findUnsupportedMarkdown(source)` using `unified` + `remark-parse` (data-model.md EditorState.unsupported, research R3)
- [X] T018 [US2] In `frontend/education-platform-web/src/components/ui/MarkdownEditor.tsx`: choose the starting view from `findUnsupportedMarkdown` (data-model.md EditorState.view), show the note in the Markdown view, and ask with Continue/Cancel before switching such a text to the formatted view
- [X] T019 [US2] Extend `RichMarkdownEditor.test.tsx`: loading each sample and reporting without an edit gives the original string, not the normalized one (`_a_`, `*` bullets) (data-model.md EditorState.baseline)

**Checkpoint**: US1 and US2 work: quickstart S3 passes.

---

## Phase 5: User Story 3 - The same editor for session descriptions and FAQ answers (Priority: P2)

**Goal**: the session and FAQ forms use the new editor with their own limits.

**Independent Test**: quickstart S4.

- [X] T020 [P] [US3] Check `frontend/education-platform-web/src/features/course-sessions/components/SessionForm.tsx` (new and edit) with the new editor: limit from data-model.md CourseSession.Description, dirty check and save; run its tests and fix any that used "Write"/"Preview"
- [X] T021 [P] [US3] Check `frontend/education-platform-web/src/features/faq/components/FaqItemForm.tsx` (new and edit): limit from data-model.md CourseFaqItem.Answer (required, so the empty-answer message still shows), dirty check and save; run its tests
- [X] T022 [US3] Confirm no screen still renders the old Write/Preview tabs: `grep` for `editor.write` and `editor.preview` in `frontend/education-platform-web/src` returns nothing (spec FR-013)

**Checkpoint**: US1–US3 work: quickstart S4 passes.

---

## Phase 6: User Story 4 - See and edit the Markdown source (Priority: P3)

**Goal**: switching between views keeps everything.

**Independent Test**: quickstart S5.

- [X] T023 [P] [US4] Extend `MarkdownEditor.test.tsx`: text typed in the Markdown view is passed to the formatted view and back unchanged; the switch is keyboard operable
- [X] T024 [US4] In `frontend/education-platform-web/src/components/ui/MarkdownEditor.tsx`: Formatted → Markdown shows data-model.md EditorState.reportedValue; Markdown → Formatted remounts the editor with the textarea's value and a new baseline; focus stays in the editing area after a switch

**Checkpoint**: all four stories work: quickstart S5 passes.

---

## Phase 7: Polish & Quality Gates

- [X] T025 Run `npm run lint`, `npm run build` and `npm test` from `frontend/education-platform-web`; fix every failure
- [X] T026 [P] Check in the `npm run build` output that Milkdown is in its own chunk loaded only by the forms (plan Performance Goals), and note the chunk size
- [ ] T027 Walk through quickstart S1–S9 with a Teacher and an Admin signed in by the user (including ro/ru, 360 pixels wide, a screen reader and the typing-speed check of SC-005); record the time S1 took for a first-time user (SC-001), any visible typing delay (SC-005), and the results and gaps under "Implementation notes" at the end of `specs/026-wysiwyg-course-description/tasks.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: none. T001 and T002 are independent.
- **Foundational (Phase 2)**: after T001. Blocks every story.
- **US1 (Phase 3)**: after Phase 2. The MVP.
- **US2 (Phase 4)**: after US1 (it extends `MarkdownEditor.tsx` and the round-trip tests).
- **US3 (Phase 5)**: after US1; independent of US2.
- **US4 (Phase 6)**: after US1; best after US2, which also changes the view switch.
- **Polish (Phase 7)**: after all stories.

### Within Each User Story

- Tests first; they fail before the implementation.
- Helpers (`lib/markdown/`) → `RichMarkdownEditor` → toolbar and dialog → `MarkdownEditor`.

### Parallel Opportunities

- T002 with T001's install; T003 and T005; T008 and T009; T011 and T012; T015 and T016; T020 and T021.

## Parallel Example: User Story 1

```text
Task: "Write RichMarkdownEditor.test.tsx round trip"   (T008)
Task: "Write MarkdownEditor.test.tsx"                  (T009)
# after T010:
Task: "Create MarkdownToolbar.tsx"                     (T011)
Task: "Create LinkDialog.tsx"                          (T012)
```

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Phases 1 and 2: packages, text, helpers, the two-view shell.
2. Phase 3: the formatted editor, toolbar, link dialog, paste.
3. **Stop and validate**: quickstart S1, S2, S6, S7.

### Incremental Delivery

1. US2: existing text and unsupported content (S3).
2. US3: session and FAQ forms checked (S4).
3. US4: view switching (S5).
4. Polish: gates, bundle check, full quickstart.

## Notes

- Frontend agent only (AGENTS.md). No backend, API or migration change (plan Constitution Check).
- New TS/TSX files: LF, 4-space indent, no semicolons, single quotes.
- Translations: CRLF, 2-space indent, written with `json.dumps(ensure_ascii=False, indent=2)`; no NBSP characters.
- Commit only when the user asks.

## Implementation notes

- T001: `@milkdown/kit`, `unified` and `remark-parse` were added. `@milkdown/react` was installed, then removed: the
  editor drives Milkdown directly, so the React binding isn't needed.
- T007, T024: `MarkdownEditor.tsx` keeps its props. A load failure (the lazy import or the editor's start) switches
  to the Markdown view with `editor.loadFailed` and hides the view switch.
- T010: Milkdown is set up in a new framework-free file,
  `src/components/ui/rich-markdown/markdown-editor-core.ts`, so the round-trip tests can run it without React. It
  leaves out the image, code block, horizontal rule and HTML schemas with their input rules, commands and keys, and
  the preset's empty-line plugin (it would save empty paragraphs as `<br />`). A remark plugin turns content the
  editor can't show into its source text (research R3, US2 scenario 4).
- T011: the preset already binds Mod-B, Mod-I, Mod-E, Mod-Shift-B and Mod-Alt-2/3. The core adds Mod-Shift-8,
  Mod-Shift-7 and Mod-K, and makes Mod-Alt-2/3 toggle back to a paragraph.
- T012, T018: the link dialog and the convert warning stop their submit from reaching the form around the editor,
  so they never save the course. The link dialog is rendered in `document.body`. It also accepts a bare email
  address as `mailto:`.
- T014, T020, T021: `CourseForm`, `SessionForm` and `FaqItemForm` needed no change, and their tests pass. The
  checks in the running app are part of T027.
- T025: lint is clean, the build succeeds, and Vitest passes 89 files with 719 tests.
- T026: the editor is its own chunk, `RichMarkdownEditor-*.js`: 342 KB, 107 KB gzipped. The main bundle contains
  no Milkdown or ProseMirror code.
- T027: still open. It needs a Teacher and an Admin signed in by the user.
