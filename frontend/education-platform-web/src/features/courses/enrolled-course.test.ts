import { describe, expect, it } from 'vitest'

import type { CourseSession, CourseSessionStatus } from '../course-sessions/types'
import type { Material } from '../materials/types'
import type { RecordingListItem, RecordingStatus } from '../recordings/types'
import { courseCounts, fileType, parseEnrolledCourseTab, quickAccess, upNextSession } from './enrolled-course'

// 021 data-model.md: EnrolledCourseTab, upNextSession, CourseCounts, QuickAccess.

function session(id: string, status: CourseSessionStatus, startsAt: string): CourseSession {
    return {
        id,
        courseId: 'c1',
        title: id,
        description: null,
        startsAt,
        endsAt: startsAt,
        status,
        createdAt: startsAt,
        updatedAt: startsAt,
    }
}

function recording(id: string, status: RecordingStatus, startedAt: string): RecordingListItem {
    return { id, sessionId: 's', sessionTitle: id, status, startedAt, endedAt: null, durationSeconds: 60 }
}

function material(id: string, fileName: string, uploadedAt: string): Material {
    return {
        id,
        title: null,
        description: null,
        fileName,
        contentType: 'application/octet-stream',
        sizeBytes: 100,
        scanStatus: 'Clean',
        uploadedAt,
    }
}

describe('parseEnrolledCourseTab', () => {
    it.each([
        ['materials', 'materials'],
        ['recordings', 'recordings'],
        ['faq', 'faq'],
        ['questions', 'questions'],
        ['overview', 'overview'],
        ['sessions', 'overview'],
        ['bogus', 'overview'],
        [null, 'overview'],
    ] as const)('reads %s as %s', (value, expected) => {
        expect(parseEnrolledCourseTab(value)).toBe(expected)
    })
})

describe('upNextSession', () => {
    it('picks the Live session that started first', () => {
        const sessions = [
            session('scheduled', 'Scheduled', '2026-12-08T08:00:00Z'),
            session('live-late', 'Live', '2026-12-08T10:00:00Z'),
            session('live-early', 'Live', '2026-12-08T09:00:00Z'),
        ]

        expect(upNextSession(sessions)?.id).toBe('live-early')
    })

    it('picks the earliest Scheduled session when none is Live', () => {
        const sessions = [
            session('later', 'Scheduled', '2026-12-10T08:00:00Z'),
            session('done', 'Completed', '2026-12-01T08:00:00Z'),
            session('sooner', 'Scheduled', '2026-12-09T08:00:00Z'),
        ]

        expect(upNextSession(sessions)?.id).toBe('sooner')
    })

    it('never picks a Completed or Cancelled session', () => {
        const sessions = [
            session('done', 'Completed', '2026-12-01T08:00:00Z'),
            session('off', 'Cancelled', '2026-12-20T08:00:00Z'),
        ]

        expect(upNextSession(sessions)).toBeNull()
        expect(upNextSession([])).toBeNull()
        expect(upNextSession(undefined)).toBeNull()
    })
})

describe('courseCounts', () => {
    it('counts each part and only Ready recordings for the header', () => {
        const counts = courseCounts({
            sessions: [session('a', 'Scheduled', '2026-12-08T08:00:00Z'), session('b', 'Cancelled', '2026-12-09T08:00:00Z')],
            materials: [material('m', 'a.pdf', '2026-12-01T08:00:00Z')],
            recordings: [
                recording('r1', 'Ready', '2026-12-01T08:00:00Z'),
                recording('r2', 'Processing', '2026-12-02T08:00:00Z'),
            ],
            faq: [{}, {}, {}],
            questions: 0,
        })

        expect(counts).toEqual({ sessions: 2, materials: 1, readyRecordings: 1, recordings: 2, faq: 3, questions: 0 })
    })

    it('is null for a part that has not loaded', () => {
        expect(courseCounts({})).toEqual({
            sessions: null, materials: null, readyRecordings: null, recordings: null, faq: null, questions: null,
        })
    })
})

describe('quickAccess', () => {
    it('offers the newest Ready recording and the newest material', () => {
        const result = quickAccess(
            [
                recording('old', 'Ready', '2026-12-01T08:00:00Z'),
                recording('processing', 'Processing', '2026-12-07T08:00:00Z'),
                recording('new', 'Ready', '2026-12-05T08:00:00Z'),
            ],
            [
                material('first', 'notes.pdf', '2026-11-01T08:00:00Z'),
                material('latest', 'Checklist.docx', '2026-12-07T08:00:00Z'),
            ],
        )

        expect(result.latestRecording?.id).toBe('new')
        expect(result.latestMaterial?.id).toBe('latest')
        expect(result.materialType).toBe('DOCX')
    })

    it('has no entries when nothing is ready or loaded', () => {
        expect(quickAccess([recording('p', 'Processing', '2026-12-07T08:00:00Z')], [])).toEqual({
            latestRecording: null,
            latestMaterial: null,
            materialType: '',
        })
        expect(quickAccess(undefined, undefined).latestRecording).toBeNull()
    })
})

describe('fileType', () => {
    it.each([
        ['report.final.docx', 'DOCX'],
        ['slides.Pdf', 'PDF'],
        ['README', ''],
        ['.env', ''],
        ['trailing.', ''],
    ])('%s → %s', (name, expected) => {
        expect(fileType(name)).toBe(expected)
    })
})
