import { describe, expect, it } from 'vitest'

import { isMaterialMessage } from './chat-messages'
import type { ClassroomChatMessage } from './types'

const base: ClassroomChatMessage = { id: '1', senderId: 'u', senderDisplayName: 'Ana', content: 'Hello', sentAt: '2026-12-06T10:00:00Z' }
const material = { id: 'm', fileName: 'notes.pdf', contentType: 'application/pdf', sizeBytes: 10, scanStatus: 'Clean' as const }

describe('isMaterialMessage', () => {
    it('is false for text', () => {
        expect(isMaterialMessage(base)).toBe(false)
        expect(isMaterialMessage({ ...base, sharedMaterial: null })).toBe(false)
    })

    it('is true for a shared material, with or without text', () => {
        expect(isMaterialMessage({ ...base, sharedMaterial: material })).toBe(true)
        expect(isMaterialMessage({ ...base, content: '', sharedMaterial: material })).toBe(true)
    })

    it('is true for a material that was deleted since', () => {
        expect(isMaterialMessage({ ...base, content: '', sharedMaterial: null })).toBe(true)
    })
})
