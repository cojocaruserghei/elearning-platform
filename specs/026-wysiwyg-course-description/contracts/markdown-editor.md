# Contract: `MarkdownEditor` (026)

The shared component used by the course form, the session form and the FAQ item form. There is no API change: the
server still receives and returns Markdown strings with today's limits.

## Props (unchanged)

| Prop | Type | Meaning |
|------|------|---------|
| `label` | string | Visible label; also labels the toolbar and the editing area |
| `value` | string | Markdown text |
| `onChange` | `(value: string) => void` | Called with the Markdown to save (see research R4 for unedited text) |
| `limit` | number | Character limit of the Markdown, shown by the counter |
| `error` | string \| null | Validation message, linked to the editing area |
| `disabled` | boolean | Read-only while the form saves |
| `rows` | number | Minimum height, in text lines |

## Behavior

- **Views**: a switch with "Formatted" and "Markdown" (translated). The formatted view is the default unless the text
  contains Markdown the editor can't show.
- **Formats**: exactly the table of research R2, from the toolbar and the shortcuts.
- **Markdown written**: CommonMark that `MarkdownContent` displays: `##`/`###` headings, `**bold**`, `*italic*`,
  `-` bullets, `1.` numbers, `[text](url)` links, `>` quotes, `` `code` ``, and line breaks inside a paragraph
  (Shift+Enter).
- **Unsupported content** (`findUnsupportedMarkdown` not empty): opens in the Markdown view with the note
  `editor.unsupportedNote`; switching to the formatted view shows `editor.convertWarning` with Continue and Cancel.
- **Links**: only `http`, `https` and `mailto`; anything else is refused in the link dialog with
  `editor.link.invalid`.
- **Counter**: `{{length}} / {{limit}}` of the reported Markdown; red above the limit.
- **Paste**: research R5.

## Translation keys (en, ro, ru)

Replaces `editor.write`, `editor.preview` and `editor.nothingToPreview`; keeps `editor.counter`.

| Key | English |
|-----|---------|
| `editor.formatted` | Formatted |
| `editor.markdown` | Markdown |
| `editor.placeholder` | Start writing… |
| `editor.toolbar` | Formatting |
| `editor.heading` | Heading |
| `editor.subheading` | Subheading |
| `editor.bold` | Bold |
| `editor.italic` | Italic |
| `editor.bulletList` | Bulleted list |
| `editor.orderedList` | Numbered list |
| `editor.link.button` | Link |
| `editor.link.title` | Add a link |
| `editor.link.url` | Web or email address |
| `editor.link.text` | Text to show |
| `editor.link.save` | Add link |
| `editor.link.remove` | Remove link |
| `editor.link.invalid` | Use a web address (https://…) or an email address (mailto:…). |
| `editor.quote` | Quote |
| `editor.code` | Inline code |
| `editor.unsupportedNote` | This text contains formatting the editor can't show, such as images or tables, so it opens as Markdown. |
| `editor.convertWarning` | Switching to the formatted view turns images, tables and HTML in this text into plain text. Continue? |
| `editor.continue` | Continue |
| `editor.cancel` | Cancel |
| `editor.markdownHint` | Formatting is saved as Markdown. |
| `editor.loadFailed` | The formatted editor couldn't load, so this text opens as Markdown. |
