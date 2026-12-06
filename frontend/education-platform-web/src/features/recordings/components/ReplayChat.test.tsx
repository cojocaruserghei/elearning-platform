import { render, screen } from '@testing-library/react'
import { beforeEach, describe, expect, it } from 'vitest'

import '../../../i18n'
import i18n from 'i18next'
import type { RecordingChatMessage } from '../types'
import { ReplayChat } from './ReplayChat'

// 013 research R8: the chat follows the video position, including seeking back.

const messages: RecordingChatMessage[] = [
    { id: 'a', senderDisplayName: 'Ana', content: 'Hello', sentAt: '2026-12-06T09:00:05Z', offsetMs: 1_000 },
    { id: 'b', senderDisplayName: 'Sam', content: 'Is the lab on Friday?', sentAt: '2026-12-06T09:12:30Z', offsetMs: 746_880 },
]

describe('ReplayChat', () => {
    beforeEach(async () => {
        await i18n.changeLanguage('en')
    })

    it('shows only the messages up to the current position', () => {
        render(<ReplayChat messages={messages} currentTime={10} />)

        expect(screen.getByText('Hello')).toBeInTheDocument()
        expect(screen.queryByText('Is the lab on Friday?')).toBeNull()
    })

    it('re-filters when the position changes, forward and back', () => {
        const { rerender } = render(<ReplayChat messages={messages} currentTime={800} />)
        expect(screen.getByText('Is the lab on Friday?')).toBeInTheDocument()

        rerender(<ReplayChat messages={messages} currentTime={2} />)
        expect(screen.queryByText('Is the lab on Friday?')).toBeNull()
        expect(screen.getByText('Hello')).toBeInTheDocument()
    })

    it('says when the session had no chat', () => {
        render(<ReplayChat messages={[]} currentTime={0} />)

        expect(screen.getByText('No chat messages in this session.')).toBeInTheDocument()
    })
})
