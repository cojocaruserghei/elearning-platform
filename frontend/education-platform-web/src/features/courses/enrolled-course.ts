import type { CourseSession } from '../course-sessions/types'
import type { Material } from '../materials/types'
import type { RecordingListItem } from '../recordings/types'

/** The tabs of the enrolled Student's course view (021 data-model.md "EnrolledCourseTab"). */
export const ENROLLED_COURSE_TABS = ['overview', 'materials', 'recordings', 'faq', 'questions'] as const

export type EnrolledCourseTab = (typeof ENROLLED_COURSE_TABS)[number]

export const DEFAULT_ENROLLED_COURSE_TAB: EnrolledCourseTab = 'overview'

/**
 * `?tab=` to a tab. `sessions` comes from the session notifications and means Overview; anything unknown is
 * Overview too (021 research R3).
 */
export function parseEnrolledCourseTab(value: string | null): EnrolledCourseTab {
    return ENROLLED_COURSE_TABS.find(tab => tab === value) ?? DEFAULT_ENROLLED_COURSE_TAB
}

const byStart = (a: CourseSession, b: CourseSession) => Date.parse(a.startsAt) - Date.parse(b.startsAt)

/** The Live session that started first, else the earliest Scheduled one, else null (021 research R4). */
export function upNextSession(sessions: readonly CourseSession[] | undefined): CourseSession | null {
    if (!sessions) {
        return null
    }

    const live = sessions.filter(session => session.status === 'Live').sort(byStart)
    if (live.length > 0) {
        return live[0]!
    }

    return sessions.filter(session => session.status === 'Scheduled').sort(byStart)[0] ?? null
}

/** A part's count, or null while it loads or after it failed (021 data-model.md "CourseCounts"). */
export interface CourseCounts {
    sessions: number | null
    materials: number | null
    readyRecordings: number | null
    recordings: number | null
    faq: number | null
    /** The student's own questions (029). */
    questions: number | null
}

export interface CourseCountSources {
    sessions?: readonly CourseSession[]
    materials?: readonly Material[]
    recordings?: readonly RecordingListItem[]
    faq?: readonly unknown[]
    /** Read in pages, so only their total is known. */
    questions?: number
}

export function courseCounts({ sessions, materials, recordings, faq, questions }: CourseCountSources): CourseCounts {
    return {
        sessions: sessions ? sessions.length : null,
        materials: materials ? materials.length : null,
        readyRecordings: recordings ? recordings.filter(recording => recording.status === 'Ready').length : null,
        recordings: recordings ? recordings.length : null,
        faq: faq ? faq.length : null,
        questions: questions ?? null,
    }
}

/** The Quick access entries (021 data-model.md "QuickAccess"). */
export interface QuickAccess {
    latestRecording: RecordingListItem | null
    latestMaterial: Material | null
    materialType: string
}

/** `report.final.docx` → `DOCX`; empty without an extension. */
export function fileType(fileName: string): string {
    const dot = fileName.lastIndexOf('.')
    return dot > 0 && dot < fileName.length - 1 ? fileName.slice(dot + 1).toUpperCase() : ''
}

function latest<T>(items: readonly T[], date: (item: T) => string): T | null {
    let best: T | null = null

    for (const item of items) {
        if (best === null || Date.parse(date(item)) > Date.parse(date(best))) {
            best = item
        }
    }

    return best
}

export function quickAccess(
    recordings: readonly RecordingListItem[] | undefined,
    materials: readonly Material[] | undefined,
): QuickAccess {
    const latestRecording = latest((recordings ?? []).filter(recording => recording.status === 'Ready'), r => r.startedAt)
    const latestMaterial = latest(materials ?? [], material => material.uploadedAt)

    return {
        latestRecording,
        latestMaterial,
        materialType: latestMaterial ? fileType(latestMaterial.fileName) : '',
    }
}
