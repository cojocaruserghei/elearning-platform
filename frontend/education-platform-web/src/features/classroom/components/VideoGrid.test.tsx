import { render, screen } from '@testing-library/react'
import i18n from 'i18next'
import { beforeEach, describe, expect, it } from 'vitest'

import '../../../i18n'
import type { StageTile } from '../hooks/use-livekit-room'
import { VideoGrid } from './VideoGrid'

function tile(identity: string, name: string, extra: Partial<StageTile> = {}): StageTile {
    return {
        key: `${identity}:camera`,
        identity,
        name,
        isLocal: false,
        isScreenShare: false,
        isTeacher: false,
        isApproved: false,
        joinedAt: 0,
        track: null,
        microphoneMuted: true,
        isSpeaking: false,
        ...extra,
    }
}

// Only the teacher and the students the teacher allowed are on the stage.
describe('VideoGrid', () => {
    beforeEach(async () => {
        await i18n.changeLanguage('en')
    })

    it('shows the teacher and allowed students, and counts the others', () => {
        render(
            <VideoGrid
                audio={[]}
                tiles={[
                    tile('t', 'Teacher', { isTeacher: true, isLocal: true }),
                    tile('s1', 'Waiting Student'),
                    tile('s2', 'Allowed Student', { isApproved: true }),
                    tile('s3', 'Another Student'),
                ]}
            />,
        )

        expect(screen.getByText('Teacher (you)')).toBeInTheDocument()
        expect(screen.getByText('Allowed Student')).toBeInTheDocument()
        expect(screen.queryByText('Waiting Student')).not.toBeInTheDocument()
        expect(screen.queryByText('Another Student')).not.toBeInTheDocument()
        expect(screen.getByText(/2 students are off the stage/)).toBeInTheDocument()
    })

    it('shows no note when every student is on the stage', () => {
        render(<VideoGrid audio={[]} tiles={[tile('t', 'Teacher', { isTeacher: true })]} />)

        expect(screen.queryByText(/off the stage/)).not.toBeInTheDocument()
    })
})
