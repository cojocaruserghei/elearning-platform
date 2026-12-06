import { describe, expect, it } from 'vitest'

import { checkShareFile, SHARE_MAX_BYTES } from './share-validation'

describe('checkShareFile', () => {
    it.each(['notes.pdf', 'slides.PPTX', 'sheet.xlsx', 'photo.jpeg', 'scan.webp'])('accepts %s', name => {
        expect(checkShareFile({ name, size: 1024 })).toBeNull()
    })

    it.each(['script.exe', 'archive.zip', 'video.mp4', 'noextension'])('refuses %s', name => {
        expect(checkShareFile({ name, size: 1024 })).toBe('type')
    })

    it('allows exactly 25 MB and refuses one byte more', () => {
        expect(SHARE_MAX_BYTES).toBe(25 * 1024 * 1024)
        expect(checkShareFile({ name: 'a.pdf', size: SHARE_MAX_BYTES })).toBeNull()
        expect(checkShareFile({ name: 'a.pdf', size: SHARE_MAX_BYTES + 1 })).toBe('tooLarge')
    })

    it('refuses an empty file', () => {
        expect(checkShareFile({ name: 'a.pdf', size: 0 })).toBe('empty')
    })
})
