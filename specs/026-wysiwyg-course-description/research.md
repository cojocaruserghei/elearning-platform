# Research: WYSIWYG Markdown Editor (026)

All unknowns from the plan's Technical Context are settled here. Versions were checked in the npm registry on
2026-12-09.

## R1. Which editor library

- **Decision**: Milkdown 7 (`@milkdown/kit` 7.24, `@milkdown/react` 7.24), headless, with the CommonMark preset
  trimmed to the formats of spec FR-002.
- **Rationale**:
  - Milkdown parses and writes Markdown with remark, the same parser family `react-markdown` (already used by
    `MarkdownContent`) uses to display it. What the editor reads is what the full displays show (course page,
    session details, FAQ tab), which is what FR-003, FR-004 and SC-004 need. The cards' short preview is unchanged.
  - It is built on ProseMirror: its schema decides which formats exist, so pasted HTML keeps only the allowed
    formats on its own (FR-009).
  - It is headless: no theme to fight, styled with Tailwind like the rest of the app.
  - React 19 is accepted (`peerDependencies` `react: *`).
- **Alternatives considered**:
  - **Tiptap 3 + `@tiptap/markdown`**: mature, but its Markdown support uses `marked`, a different parser from the
    display side, so small differences between editor and page are possible.
  - **MDXEditor 4**: has a built-in source view, but it targets MDX and brings a large, styled UI that would need
    overriding.
  - **Lexical + `@lexical/markdown`**: Markdown conversion is pattern-based and lossy for nested lists and quotes.
  - **Keep the textarea and add a toolbar**: still shows raw Markdown, so it does not meet the request.

## R2. Formats offered and how they map to Markdown

- **Decision**: the editor's schema has paragraph, heading, bold, italic, bulleted list, numbered list, list item,
  link, quote, inline code and hard break. Nothing else: no image, code block, horizontal rule, HTML or table nodes.

  | Toolbar button | Markdown written | Shortcut |
  |----------------|------------------|----------|
  | Heading | `## ` | Ctrl/Cmd+Alt+2 |
  | Subheading | `### ` | Ctrl/Cmd+Alt+3 |
  | Bold | `**text**` | Ctrl/Cmd+B |
  | Italic | `*text*` | Ctrl/Cmd+I |
  | Bulleted list | `- ` | Ctrl/Cmd+Shift+8 |
  | Numbered list | `1. ` | Ctrl/Cmd+Shift+7 |
  | Link | `[text](url)` | Ctrl/Cmd+K |
  | Quote | `> ` | Ctrl/Cmd+Shift+B |
  | Inline code | `` `code` `` | Ctrl/Cmd+E |

- **Rationale**: exactly what `MarkdownContent` displays (spec Clarifications, FR-002). `#` headings in older text
  are still shown as headings; the toolbar offers only two levels.
- **Alternatives considered**: offering all six heading levels: more choice than the pages can visually tell apart
  (they render h1 and h2 the same size as h3).

## R3. Detecting text the editor can't show (FR-005)

- **Decision**: a pure function `findUnsupportedMarkdown(source)` parses the text with `unified` + `remark-parse`
  (the versions `react-markdown` already brings, added as direct dependencies) and lists the node types outside the
  R2 set: `image`, `imageReference`, `html`, `code` (block), `thematicBreak`, `table`, `definition`,
  `linkReference`, `footnoteDefinition`. A text with any of them opens in the Markdown view with a note; switching
  to the formatted view first asks for confirmation.
- **Rationale**: one parse of at most 4,000 characters is instant, and the check runs on the same syntax tree the
  page uses, so the decision matches what readers see.
- **Alternatives considered**: letting the editor drop unknown nodes and comparing the output: needs the editor
  loaded before deciding which view to show, and gives no list for the note.

## R4. Not changing text the user did not edit (FR-004, SC-002)

- **Decision**: when the editor loads, it records `baseline = serialize(parse(value))`. On every change it reports
  the original `value` when the new Markdown equals `baseline`, and the new Markdown otherwise.
- **Rationale**: Milkdown may normalize Markdown (`_a_` becomes `*a*`, `*` list markers become `-`). Without this,
  only opening a form would change the value: the forms' "unsaved changes" warning (they compare strings) would
  fire, and an unchanged save would rewrite stored text. Normalizing changes how the text is written, not how it
  looks, so once the user does edit, storing the normalized form is fine (FR-004 is about display).
- **Alternatives considered**: always saving the normalized form: false "unsaved changes" warnings.

## R5. Pasting (FR-009, clarification 2)

- **Decision**:
  - HTML on the clipboard (word processors, web pages) is parsed by the editor's schema; unknown formats are
    dropped and their text kept.
  - Plain text that looks like Markdown is inserted in two steps that undo separately: first the text as pasted,
    then its conversion to formatting. One undo right after the paste removes the conversion and leaves the
    pasted characters.
  - Plain text is always inserted; Markdown the editor can't show (an image line, HTML) stays as text.
- **Rationale**: matches the clarification (pasted Markdown becomes formatting; undo restores the characters).
- **Alternatives considered**: Milkdown's stock clipboard plugin alone: converts in one step, so undo removes the
  whole paste.

## R6. Links (FR-007)

- **Decision**: move `safeUrl` out of `MarkdownContent.tsx` into `src/lib/markdown/safe-url.ts`, used by both the
  display and the editor's link dialog. The dialog refuses anything but `http`, `https` and `mailto` with a
  message; `www.example.com` is accepted as `https://www.example.com`.
- **Rationale**: one rule for what may be a link, in both places.

## R7. Views, counter and the shared component

- **Decision**: `MarkdownEditor` keeps its props (`label`, `value`, `onChange`, `limit`, `error`, `disabled`,
  `rows`) so the three forms do not change. Inside it:
  - a "Formatted" / "Markdown" switch replaces "Write" / "Preview";
  - the Markdown view is today's textarea;
  - the counter counts the value reported to the form (the Markdown that will be saved, FR-006);
  - the formatted editor is loaded with `React.lazy`, so its code is downloaded only by Teachers and Admins who
    open a form; while it loads the textarea shows, disabled, and if it fails to load the Markdown view opens with
    a note, so the form stays usable.
- **Rationale**: no change to the forms, validation or API; students never download the editor.

## R8. Accessibility (FR-010)

- **Decision**: the toolbar is `role="toolbar"` with one tab stop and arrow-key movement; each button has a
  translated label and `aria-pressed`. The editing area is `role="textbox"` with `aria-multiline`, linked to the
  label, the counter and any error by `aria-labelledby` and `aria-describedby`. The link dialog is a labelled
  dialog that returns focus to the editor.

## R9. Testing

- **Decision**:
  - Vitest unit tests for `findUnsupportedMarkdown`, `safeUrl` and the R4 baseline rule (pure functions).
  - Component tests for `MarkdownEditor`: the starting view, the note, the switch warning, the counter, labels in
    en/ro/ru. The formatted editor is replaced by a small stand-in in these tests, since jsdom cannot type into
    contenteditable areas.
  - A round-trip test that loads every sample Markdown text (headings, nested lists, quotes, links, emphasis,
    inline code) into a headless Milkdown editor in jsdom and checks that `react-markdown` renders the output the
    same as the input.
  - Typing, pasting, shortcuts and screen-reader checks go to the quickstart (manual), with the performance check
    of SC-005.
