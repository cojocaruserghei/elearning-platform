# Data Model: WYSIWYG Markdown Editor (026)

No stored data changes: no new entity, field, enum or migration. The three texts stay Markdown, with the limits they
have today.

## Edited texts (existing)

| Entity.field | Limit | Edited on | Shown on |
|--------------|-------|-----------|----------|
| Course.Description | 4,000 characters of Markdown, may be empty | New course, Course details | Course page, course card, catalog card |
| CourseSession.Description | 4,000 characters of Markdown, may be empty | Session form (new, edit) | Sessions tab, session details |
| CourseFaqItem.Answer | 4,000 characters of Markdown, required | FAQ item form (new, edit) | FAQ tab |

The limits are unchanged and still checked by the API. The editor counts the Markdown it will send, so the counter
and the API agree (spec FR-006).

## EditorState (frontend only, not stored)

| Field | Values | Rule |
|-------|--------|------|
| `EditorState.view` | `formatted` / `markdown` | Starts as `markdown` when `unsupported` is not empty, otherwise `formatted` (FR-005) |
| `EditorState.unsupported` | list of Markdown node types | From `findUnsupportedMarkdown(value)` (research R3); recomputed when switching views |
| `EditorState.baseline` | Markdown text | `serialize(parse(value))` when the formatted view loads (research R4) |
| `EditorState.reportedValue` | Markdown text | The original value while the editor's Markdown equals `baseline`, otherwise the editor's Markdown |

### View changes

- `formatted` → `markdown`: always allowed; the textarea shows the reported value.
- `markdown` → `formatted`: allowed at once when `unsupported` is empty; otherwise only after the user confirms the
  warning that those parts will become plain text.
