import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import i18n from 'i18next'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../i18n'
import type { CatalogCourseItem, CatalogCourseList } from '../features/catalog/types'
import { ApiError } from '../lib/api-client'
import { LandingPage } from './LandingPage'

const getCatalogCourses = vi.hoisted(() => vi.fn())

vi.mock('../features/catalog/api/catalog-api', () => ({
    catalogApi: { getCatalogCourses },
}))

function course(index: number): CatalogCourseItem {
    return {
        id: `c${index}`,
        title: `Course ${index}`,
        excerpt: `About course ${index}`,
        teacherDisplayName: `Teacher ${index}`,
        nextSessionStartsAt: null,
        upcomingSessionCount: 0,
        coverUrl: null,
    }
}

function list(count: number): CatalogCourseList {
    return {
        items: Array.from({ length: count }, (_, index) => course(index + 1)),
        totalCount: count,
        pageNumber: 1,
        pageSize: 6,
        totalPages: count > 0 ? 1 : 0,
    }
}

function Landed() {
    const location = useLocation()
    return <p data-testid="landed">{location.pathname + location.search}</p>
}

function renderLanding() {
    const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })

    return render(
        <QueryClientProvider client={client}>
            <MemoryRouter initialEntries={['/']}>
                <Routes>
                    <Route path="/" element={<LandingPage />} />
                    <Route path="*" element={<Landed />} />
                </Routes>
            </MemoryRouter>
        </QueryClientProvider>,
    )
}

// 024 contracts/ui.md "LandingPage sections".
describe('LandingPage', () => {
    beforeEach(async () => {
        getCatalogCourses.mockReset()
        await i18n.changeLanguage('en')
    })

    describe('US1: what the platform offers', () => {
        it('shows the headline and the two primary actions', async () => {
            getCatalogCourses.mockResolvedValue(list(0))

            renderLanding()

            expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('Live online courses with real teachers')
            expect(screen.getAllByRole('link', { name: 'Create a free account' }).length).toBeGreaterThan(0)
            expect(screen.getAllByRole('link', { name: 'Browse all courses' }).length).toBeGreaterThan(0)
            await screen.findByText('New courses are coming soon.')
        })

        it('asks the catalog for its first 6 courses in the default order', async () => {
            getCatalogCourses.mockResolvedValue(list(6))

            renderLanding()

            await screen.findByRole('link', { name: 'Course 1' })
            expect(getCatalogCourses).toHaveBeenCalledWith({ page: 1, pageSize: 6 })
        })

        it('shows one card per course, each opening the catalog course page', async () => {
            getCatalogCourses.mockResolvedValue(list(6))

            renderLanding()

            const courses = await screen.findByRole('list', { name: 'Open courses' })
            expect(within(courses).getAllByRole('listitem')).toHaveLength(6)
            expect(screen.getByRole('link', { name: 'Course 3' })).toHaveAttribute('href', '/catalog/c3')
        })

        it('says new courses are coming when none are open', async () => {
            getCatalogCourses.mockResolvedValue(list(0))

            renderLanding()

            expect(await screen.findByText('New courses are coming soon.')).toBeInTheDocument()
            expect(screen.queryByRole('list', { name: 'Open courses' })).not.toBeInTheDocument()
        })

        it('keeps the page usable when the courses fail, and tries again on request', async () => {
            getCatalogCourses.mockRejectedValueOnce(new ApiError('Too many requests', 429))
            getCatalogCourses.mockResolvedValueOnce(list(2))

            renderLanding()

            expect(await screen.findByText("We couldn't load the courses right now.")).toBeInTheDocument()
            expect(screen.getByRole('heading', { level: 1 })).toBeInTheDocument()
            expect(screen.getAllByRole('link', { name: 'Create a free account' }).length).toBeGreaterThan(0)

            fireEvent.click(screen.getByRole('button', { name: 'Try again' }))

            expect(await screen.findByRole('link', { name: 'Course 2' })).toBeInTheDocument()
            expect(getCatalogCourses).toHaveBeenCalledTimes(2)
        })

        it('links the courses section to the full catalog', async () => {
            getCatalogCourses.mockResolvedValue(list(1))

            renderLanding()

            await screen.findByRole('link', { name: 'Course 1' })
            for (const link of screen.getAllByRole('link', { name: 'Browse all courses' })) {
                expect(link).toHaveAttribute('href', '/catalog')
            }
        })

        it('explains how it works in three steps', async () => {
            getCatalogCourses.mockResolvedValue(list(0))

            renderLanding()

            const steps = screen.getByRole('list', { name: 'How it works' })
            expect(within(steps).getAllByRole('listitem')).toHaveLength(3)
            expect(steps.tagName).toBe('OL')
            await screen.findByText('New courses are coming soon.')
        })

        it('sets the tab title and description, and restores them when it goes (FR-010)', async () => {
            getCatalogCourses.mockResolvedValue(list(0))
            document.title = 'Education Platform'

            const { unmount } = renderLanding()

            expect(document.title).toBe('Education Platform: live online courses')
            expect(document.head.querySelector('meta[name="description"]')).toHaveAttribute(
                'content',
                'Live online courses with real teachers. Browse open courses, create a free account and enroll in minutes.',
            )
            await screen.findByText('New courses are coming soon.')

            unmount()

            expect(document.title).toBe('Education Platform')
        })

        it('shows no e-mail address (FR-008)', async () => {
            getCatalogCourses.mockResolvedValue(list(6))

            const { container } = renderLanding()

            await screen.findByRole('link', { name: 'Course 6' })
            expect(container.textContent).not.toContain('@')
        })
    })

    describe('US2: from the landing page to an enrollment', () => {
        it('sends every "Create a free account" to sign-up, returning to the catalog', async () => {
            getCatalogCourses.mockResolvedValue(list(0))

            renderLanding()

            const links = screen.getAllByRole('link', { name: 'Create a free account' })
            expect(links).toHaveLength(2)
            for (const link of links) {
                expect(link).toHaveAttribute('href', '/register?returnTo=%2Fcatalog')
            }
            await screen.findByText('New courses are coming soon.')
        })

        it('opens the catalog with the trimmed search', async () => {
            getCatalogCourses.mockResolvedValue(list(0))

            renderLanding()

            fireEvent.change(screen.getByRole('searchbox', { name: 'Search courses' }), { target: { value: ' popescu ' } })
            fireEvent.click(screen.getByRole('button', { name: 'Search' }))

            await waitFor(() => expect(screen.getByTestId('landed')).toHaveTextContent('/catalog?search=popescu'))
        })

        it('opens the whole catalog for an empty search', async () => {
            getCatalogCourses.mockResolvedValue(list(0))

            renderLanding()

            fireEvent.click(screen.getByRole('button', { name: 'Search' }))

            await waitFor(() => expect(screen.getByTestId('landed').textContent).toBe('/catalog'))
        })

        it('limits the search to 200 characters and labels it', async () => {
            getCatalogCourses.mockResolvedValue(list(0))

            renderLanding()

            expect(screen.getByRole('searchbox', { name: 'Search courses' })).toHaveAttribute('maxLength', '200')
            await screen.findByText('New courses are coming soon.')
        })
    })
})
