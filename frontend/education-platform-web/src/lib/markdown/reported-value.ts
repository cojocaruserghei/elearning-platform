/**
 * What the editor reports to the form (026 data-model EditorState.reportedValue, research R4): the
 * original text while the editor's Markdown equals the baseline recorded when the text was loaded,
 * so opening and saving a text never rewrites it; the editor's Markdown once the user changes it.
 */
export function reportedValue(original: string, baseline: string, current: string): string {
    return current === baseline ? original : current
}
