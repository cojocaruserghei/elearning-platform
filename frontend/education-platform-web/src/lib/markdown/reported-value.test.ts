import { describe, expect, it } from 'vitest'

import { reportedValue } from './reported-value'

// 026 data-model EditorState.baseline / EditorState.reportedValue (research R4).
describe('reportedValue', () => {
    const original = 'Some _emphasis_ and\n\n* a bullet'
    const baseline = 'Some *emphasis* and\n\n- a bullet\n'

    it('reports the original text while the editor holds the loaded content', () => {
        expect(reportedValue(original, baseline, baseline)).toBe(original)
    })

    it('reports the editor Markdown once it differs', () => {
        const edited = 'Some **emphasis** and\n\n- a bullet\n'

        expect(reportedValue(original, baseline, edited)).toBe(edited)
    })

    it('goes back to the original text when an edit is undone', () => {
        const edited = 'Some *emphasis* and more\n\n- a bullet\n'

        expect(reportedValue(original, baseline, edited)).toBe(edited)
        expect(reportedValue(original, baseline, baseline)).toBe(original)
    })

    it('reports an empty string for an empty editor', () => {
        expect(reportedValue('', '', '')).toBe('')
        expect(reportedValue('', '\n', '\n')).toBe('')
    })
})
