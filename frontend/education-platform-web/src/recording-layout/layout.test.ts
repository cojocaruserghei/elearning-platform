import { describe, expect, it } from 'vitest'

import { computeLayout, gridColumns, playAudioTrack, type LayoutParticipant } from './layout'

function participant(identity: string, overrides: Partial<LayoutParticipant> = {}): LayoutParticipant {
    return {
        identity,
        name: identity.toUpperCase(),
        role: 'participant',
        isRecorder: false,
        hasCamera: true,
        hasScreenShare: false,
        ...overrides,
    }
}

const teacher = participant('teacher', { role: 'moderator' })
const recorder = participant('EG_recorder', { isRecorder: true, hasCamera: false, role: undefined })

describe('computeLayout', () => {
    it('shows a moderator screen share full frame and hides the cameras', () => {
        const layout = computeLayout([
            participant('sam'),
            { ...teacher, hasScreenShare: true },
            participant('ana', { hasScreenShare: true }),
        ])

        expect(layout).toEqual({
            kind: 'fullscreen',
            tile: { key: 'teacher:screen', identity: 'teacher', name: 'TEACHER', source: 'screen', large: false },
        })
    })

    it('shows a student screen share as the largest tile with the cameras around it', () => {
        const layout = computeLayout([participant('sam', { hasScreenShare: true }), teacher, participant('ana')])

        expect(layout.kind).toBe('grid')
        if (layout.kind !== 'grid') return
        expect(layout.tiles.map((tile) => [tile.key, tile.large])).toEqual([
            ['sam:screen', true],
            ['teacher:camera', false],
            ['sam:camera', false],
            ['ana:camera', false],
        ])
        expect(layout.columns).toBe(3)
    })

    it('shows an equal grid of cameras, moderators first, with name tiles for participants without video', () => {
        const layout = computeLayout([participant('sam', { hasCamera: false }), participant('ana'), teacher])

        expect(layout).toEqual({
            kind: 'grid',
            columns: 2,
            tiles: [
                { key: 'teacher:camera', identity: 'teacher', name: 'TEACHER', source: 'camera', large: false },
                { key: 'sam:camera', identity: 'sam', name: 'SAM', source: 'placeholder', large: false },
                { key: 'ana:camera', identity: 'ana', name: 'ANA', source: 'camera', large: false },
            ],
        })
    })

    it('never draws the recorder', () => {
        const layout = computeLayout([recorder, participant('sam')])

        expect(layout.kind).toBe('grid')
        if (layout.kind !== 'grid') return
        expect(layout.tiles.map((tile) => tile.identity)).toEqual(['sam'])
    })

    it('is empty when only the recorder is in the room', () => {
        expect(computeLayout([recorder])).toEqual({ kind: 'empty' })
    })
})

describe('gridColumns', () => {
    it.each([
        [0, 1],
        [1, 1],
        [2, 2],
        [4, 2],
        [5, 3],
        [10, 4],
    ])('fits %i cells in %i columns', (cells, columns) => {
        expect(gridColumns(cells)).toBe(columns)
    })
})

describe('playAudioTrack', () => {
    it('attaches the track unmuted and playing', () => {
        const container = document.createElement('div')
        const element = document.createElement('audio')
        element.muted = true

        const attached = playAudioTrack({ attach: () => element }, container)

        expect(attached).toBe(element)
        expect(attached.muted).toBe(false)
        expect(attached.autoplay).toBe(true)
        expect(container.contains(attached)).toBe(true)
    })
})
