import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render } from '@testing-library/react'
import type { ReactNode } from 'react'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom'
import { vi } from 'vitest'

import { ToastProvider } from '../../../../components/ui/Toast'
import { currentUserApi } from '../../../auth/api/current-user-api'
import { courseSessionsApi } from '../../../course-sessions/api/course-sessions-api'
import type { CourseSession, CourseSessionStatus } from '../../../course-sessions/types'
import { enrollmentsApi } from '../../../enrollments/api/enrollments-api'
import type { Enrollment, EnrollmentStatus } from '../../../enrollments/types'
import { faqApi } from '../../../faq/api/faq-api'
import { materialsApi } from '../../../materials/api/materials-api'
import type { Material } from '../../../materials/types'
import { questionsApi } from '../../../questions/api/questions-api'
import { conversation, message, question, questionsPage } from '../../../questions/components/question-test-utils'
import { recordingsApi } from '../../../recordings/api/recordings-api'
import type { RecordingListItem, RecordingStatus } from '../../../recordings/types'
import type { Course } from '../../types'

// Shared fixtures for the 021 enrolled-view tests. Each API is stubbed, so the real hooks and sections run.

export function course(overrides: Partial<Course> = {}): Course {
    return {
        id: 'c1',
        title: 'Production-Ready APIs',
        description: 'Eight safeguards that make an API safe to ship.',
        teacherId: 'teacher',
        status: 'Published',
        createdAt: '2026-12-01T10:00:00Z',
        updatedAt: '2026-12-01T10:00:00Z',
        coverUrl: '/api/public/course-covers/c1/v1/card',
        coverBannerUrl: '/api/public/course-covers/c1/v1/banner',
        ...overrides,
    }
}

export function session(id: string, status: CourseSessionStatus, startsAt: string, extra: Partial<CourseSession> = {}): CourseSession {
    return {
        id,
        courseId: 'c1',
        title: `Session ${id}`,
        description: null,
        startsAt,
        endsAt: new Date(Date.parse(startsAt) + 60 * 60 * 1000).toISOString(),
        status,
        createdAt: startsAt,
        updatedAt: startsAt,
        ...extra,
    }
}

export function recording(id: string, status: RecordingStatus, startedAt: string, durationSeconds = 387): RecordingListItem {
    return { id, sessionId: 's1', sessionTitle: `Recording ${id}`, status, startedAt, endedAt: null, durationSeconds }
}

export function material(id: string, fileName: string, uploadedAt: string, sizeBytes = 12 * 1024): Material {
    return {
        id,
        title: null,
        description: null,
        fileName,
        contentType: 'application/octet-stream',
        sizeBytes,
        scanStatus: 'Clean',
        uploadedAt,
    }
}

export function enrollment(status: EnrollmentStatus): Enrollment {
    return {
        id: 'e1',
        courseId: 'c1',
        studentId: 'student',
        status,
        enrolledAt: '2026-11-01T10:00:00Z',
        withdrawnAt: status === 'Withdrawn' ? '2026-11-20T10:00:00Z' : null,
        isBlocked: false,
    }
}

export interface Data {
    enrollment?: Enrollment | null | 'pending' | 'error'
    sessions?: CourseSession[] | 'error'
    materials?: Material[] | 'error'
    recordings?: RecordingListItem[] | 'error'
    faq?: number | 'error'
    questions?: number | 'error'
}

const never = () => new Promise<never>(() => {})

/** Stubs every API the enrolled view reads. Pass `'error'` to make one fail. */
export function stubApis(data: Data = {}) {
    const fail = () => Promise.reject(new Error('boom'))

    vi.spyOn(currentUserApi, 'getCurrentUser').mockResolvedValue({
        id: 'student',
        email: 'student@example.test',
        userName: 'student',
        displayName: 'Student',
        emailConfirmed: true,
        roles: ['Student'],
    })

    const enrolled = data.enrollment === undefined ? enrollment('Active') : data.enrollment
    vi.spyOn(enrollmentsApi, 'getMyCourseEnrollment').mockImplementation(() =>
        enrolled === 'pending' ? never() : enrolled === 'error' ? fail() : Promise.resolve(enrolled))

    vi.spyOn(courseSessionsApi, 'getCourseSessions').mockImplementation(() =>
        data.sessions === 'error' ? fail() : Promise.resolve({ sessions: data.sessions ?? [] }))

    vi.spyOn(materialsApi, 'getMaterials').mockImplementation(() =>
        data.materials === 'error' ? fail() : Promise.resolve({ materials: data.materials ?? [], usage: null }))

    vi.spyOn(recordingsApi, 'getCourseRecordings').mockImplementation(() =>
        data.recordings === 'error' ? fail() : Promise.resolve({ recordings: data.recordings ?? [] }))

    const questionCount = data.questions === 'error' ? 0 : data.questions ?? 0
    vi.spyOn(questionsApi, 'getQuestions').mockImplementation(() =>
        data.questions === 'error'
            ? fail()
            : Promise.resolve(questionsPage(Array.from({ length: questionCount }, (_, index) =>
                question({ id: `q${index}`, text: `Asked ${index + 1}` })))))
    vi.spyOn(questionsApi, 'getMessages').mockImplementation(() => Promise.resolve(conversation([message('m1')])))

    const faqCount = data.faq === 'error' ? 0 : data.faq ?? 0
    vi.spyOn(faqApi, 'getFaq').mockImplementation(() =>
        data.faq === 'error'
            ? fail()
            : Promise.resolve({
                items: Array.from({ length: faqCount }, (_, index) => ({
                    id: `f${index}`,
                    question: `Question ${index + 1}?`,
                    answer: `Answer ${index + 1}.`,
                    sortOrder: index,
                    updatedAt: '2026-12-01T10:00:00Z',
                })),
            }))
}

// A test helper, never hot-reloaded.
// eslint-disable-next-line react-refresh/only-export-components
function LocationProbe() {
    const location = useLocation()
    return <output data-testid="location">{location.pathname + location.search}</output>
}

/** Renders `ui` at `entry` on `/courses/:id`, with a fresh query client (no retries). */
export function renderAt(ui: ReactNode, entry = '/courses/c1') {
    const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })

    return render(
        <QueryClientProvider client={client}>
            <ToastProvider>
                <MemoryRouter initialEntries={[entry]}>
                    <Routes>
                        <Route path="/courses/:id" element={<>{ui}<LocationProbe /></>} />
                        <Route path="*" element={<LocationProbe />} />
                    </Routes>
                </MemoryRouter>
            </ToastProvider>
        </QueryClientProvider>,
    )
}
