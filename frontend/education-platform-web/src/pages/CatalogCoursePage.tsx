import { ArrowLeft, UserRound } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link, Navigate, useParams, useSearchParams } from 'react-router-dom'

import { MarkdownContent } from '../components/ui/MarkdownContent'
import { PageContainer } from '../components/ui/PageContainer'
import { CourseCover } from '../features/course-covers/components/CourseCover'
import { ApiError } from '../lib/api-client'
import { CatalogEnrollButton } from '../features/catalog/components/CatalogEnrollButton'
import { CatalogRequestError } from '../features/catalog/components/CatalogRequestError'
import { CatalogSchedule } from '../features/catalog/components/CatalogSchedule'
import { useCatalogCourse } from '../features/catalog/hooks/use-catalog-course'
import { useSignedInAdmin } from '../features/auth/hooks/use-signed-in-admin'
import { InvitationBanner } from '../features/invitations/components/InvitationBanner'

/**
 * 006 User Story 2: one Published course with its description and public schedule. Opened from an
 * invitation link (`?invitation=`), it shows the invitation banner and enrolls with the token (008 US2).
 */
export function CatalogCoursePage() {
    const { t } = useTranslation()
    const { id = '' } = useParams()
    const [searchParams] = useSearchParams()
    const invitationToken = searchParams.get('invitation')?.trim() || null
    const banner = invitationToken ? <InvitationBanner courseId={id} token={invitationToken} /> : null
    const { data: course, isPending, isError, error, refetch } = useCatalogCourse(id)
    // 016 FR-008: Admins open the course page with its full actions instead.
    const isAdmin = useSignedInAdmin()

    if (isAdmin) {
        return <Navigate to={`/courses/${id}`} replace />
    }

    const backLink = (
        <Link
            to="/catalog"
            className="inline-flex items-center gap-1.5 text-sm font-medium text-slate-600 hover:text-slate-900"
        >
            <ArrowLeft size={16} aria-hidden="true" />
            {t('catalog.backToCatalog')}
        </Link>
    )

    if (isPending) {
        return (
            <PageContainer>
                {backLink}
                <div className="animate-pulse space-y-4" aria-busy="true" aria-label={t('common.loading')}>
                    <div className="h-7 w-1/2 rounded bg-slate-200" />
                    <div className="h-4 w-1/4 rounded bg-slate-100" />
                    <div className="h-32 rounded-xl bg-white" />
                </div>
            </PageContainer>
        )
    }

    // 006 FR-006: a course that isn't (or is no longer) Published gives 404.
    if (isError && error instanceof ApiError && error.status === 404) {
        return (
            <PageContainer>
                {backLink}
                {banner}
                <div className="rounded-xl border border-slate-200 bg-white p-8 text-center">
                    <h2 className="text-lg font-semibold text-slate-900">{t('catalog.notAvailableTitle')}</h2>
                    <p className="mt-1 text-sm text-slate-500">{t('catalog.notAvailableDescription')}</p>
                </div>
            </PageContainer>
        )
    }

    if (isError || !course) {
        return (
            <PageContainer>
                {backLink}
                <CatalogRequestError error={error} onRetry={() => void refetch()} />
            </PageContainer>
        )
    }

    return (
        <PageContainer>
            {backLink}
            {banner}

            {/* 019 FR-009: the banner above the title. */}
            <CourseCover url={course.coverBannerUrl} title={course.title} size="banner" className="max-h-72 rounded-xl" />

            <div className="flex flex-col gap-6 lg:flex-row lg:items-start lg:justify-between">
                <div>
                    <h2 className="text-2xl font-semibold tracking-tight text-slate-900">{course.title}</h2>
                    <p className="mt-2 flex items-center gap-1.5 text-sm text-slate-600">
                        <UserRound size={16} aria-hidden="true" className="text-slate-400" />
                        {t('catalog.taughtBy', { name: course.teacherDisplayName })}
                    </p>
                </div>

                <div className="shrink-0">
                    <CatalogEnrollButton courseId={course.id} invitationToken={invitationToken} />
                </div>
            </div>

            <section aria-labelledby="catalog-about" className="rounded-xl border border-slate-200 bg-white p-6">
                <h3 id="catalog-about" className="mb-3 text-base font-semibold text-slate-900">
                    {t('catalog.about')}
                </h3>
                {course.description
                    ? <MarkdownContent>{course.description}</MarkdownContent>
                    : <p className="text-sm text-slate-500">{t('catalog.noDescription')}</p>}
            </section>

            <section aria-labelledby="catalog-schedule" className="space-y-3">
                <h3 id="catalog-schedule" className="text-base font-semibold text-slate-900">
                    {t('catalog.schedule')}
                </h3>
                <CatalogSchedule sessions={course.sessions} />
            </section>
        </PageContainer>
    )
}
