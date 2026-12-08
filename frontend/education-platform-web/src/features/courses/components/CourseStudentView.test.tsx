import { screen } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import i18n from 'i18next'
import { CourseStudentView } from './CourseStudentView'
import { course, enrollment, renderAt, stubApis } from './enrolled/enrolled-test-utils'

// 021 T009: who sees which view (contracts/ui.md "Who gets which view", FR-001, FR-002, research R1).

describe('CourseStudentView', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
    })

    it('gives a Student with an Active enrollment the workspace', async () => {
        stubApis({ enrollment: enrollment('Active') })

        const { container } = renderAt(<CourseStudentView course={course()} />)

        expect(await screen.findByText('Enrolled')).toBeInTheDocument()
        expect(screen.getByRole('heading', { name: 'About this course' })).toBeInTheDocument()
        expect(screen.getByText('Active enrollment')).toBeInTheDocument()
        // The side-column cover, not the banner (research R6).
        expect(container.querySelector('img')?.getAttribute('src')).toMatch(/\/v1\/card$/)
    })

    it.each([
        ['a withdrawn Student', enrollment('Withdrawn')],
        ['someone not enrolled', null],
        ['a failed enrollment read', 'error'],
    ] as const)('gives %s the read-only view with the banner', async (_, value) => {
        stubApis({ enrollment: value })

        const { container } = renderAt(<CourseStudentView course={course()} />)

        expect(await screen.findByRole('heading', { name: 'Sessions' })).toBeInTheDocument()
        expect(screen.queryByText('Enrolled')).not.toBeInTheDocument()
        expect(screen.queryByText('About this course')).not.toBeInTheDocument()
        expect(container.querySelector('img')?.getAttribute('src')).toMatch(/\/v1\/banner$/)
    })

    it('shows only the skeleton while the enrollment loads', () => {
        stubApis({ enrollment: 'pending' })

        renderAt(<CourseStudentView course={course()} />)

        expect(screen.getByTestId('course-skeleton')).toBeInTheDocument()
        expect(screen.queryByRole('heading', { name: 'Sessions' })).not.toBeInTheDocument()
        expect(screen.queryByText('Enrolled')).not.toBeInTheDocument()
    })
})
