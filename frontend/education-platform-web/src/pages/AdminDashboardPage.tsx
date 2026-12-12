import { useQueryClient } from '@tanstack/react-query'
import { Clock, FileText, RotateCw, UserCheck, UserX } from 'lucide-react'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'

import { PageContainer } from '../components/ui/PageContainer'
import { PageHeader } from '../components/ui/PageHeader'
import { adminDashboardQueryKeys } from '../features/admin-dashboard/api/admin-dashboard-api'
import { CourseSizeChart } from '../features/admin-dashboard/components/CourseSizeChart'
import { CourseStatusChart } from '../features/admin-dashboard/components/CourseStatusChart'
import { DashboardSection } from '../features/admin-dashboard/components/DashboardSection'
import { EnrollmentTrendChart } from '../features/admin-dashboard/components/EnrollmentTrendChart'
import { StatCard } from '../features/admin-dashboard/components/StatCard'
import { TopCoursesList } from '../features/admin-dashboard/components/TopCoursesList'
import { TrendRangeSelector } from '../features/admin-dashboard/components/TrendRangeSelector'
import { formatCount, formatDuration, formatLoadedAt } from '../features/admin-dashboard/format'
import { useCourseEnrollmentStats } from '../features/admin-dashboard/hooks/use-course-enrollment-stats'
import { useDashboardSummary } from '../features/admin-dashboard/hooks/use-dashboard-summary'
import { useEnrollmentTrend } from '../features/admin-dashboard/hooks/use-enrollment-trend'
import type { DashboardSummary, TrendRange } from '../features/admin-dashboard/types'
import { currentUserQueryKeys } from '../features/auth/hooks/use-current-user'
import { ApiError } from '../lib/api-client'
import { formatBytes } from '../lib/format-bytes'

/** 028: the whole platform at a glance, for Admins, at `/` and `/admin/dashboard`. */
export function AdminDashboardPage() {
    const { t, i18n } = useTranslation()
    const queryClient = useQueryClient()
    const [range, setRange] = useState<TrendRange>('Last30Days')
    const summary = useDashboardSummary()
    const courseStats = useCourseEnrollmentStats()
    const trend = useEnrollmentTrend(range)
    const queries = [summary, courseStats, trend]

    // The Admin role was removed while the page was open: with the roles read again, the route around this page
    // moves the user to their own dashboard. Someone who still is an Admin stays here and sees the errors.
    const isForbidden = queries.some(({ error }) => error instanceof ApiError && error.status === 403)
    useEffect(() => {
        if (isForbidden) {
            void queryClient.invalidateQueries({ queryKey: currentUserQueryKeys.all })
        }
    }, [isForbidden, queryClient])

    // The sections load on their own; the oldest time is true for all of them.
    const loadedAt = queries.flatMap(({ data }) => data?.generatedAt ?? []).sort()[0]
    const isFetching = queries.some(query => query.isFetching)
    const isTrendEmpty = trend.data?.totals.enrollments === 0 && trend.data.totals.registrations === 0

    return (
        <PageContainer>
            <PageHeader
                title={t('adminDashboard.title')}
                description={t('adminDashboard.subtitle')}
                actions={
                    <>
                        {loadedAt && (
                            <p className="text-sm text-slate-600">
                                {t('adminDashboard.loadedAt', { time: formatLoadedAt(loadedAt, i18n.language) })}
                            </p>
                        )}
                        <button
                            type="button"
                            onClick={() => void queryClient.invalidateQueries({ queryKey: adminDashboardQueryKeys.all })}
                            disabled={isFetching}
                            className="inline-flex items-center gap-2 rounded-lg border border-slate-200 bg-white px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-60"
                        >
                            <RotateCw size={16} aria-hidden="true" className={isFetching ? 'animate-spin' : ''} />
                            {t('adminDashboard.refresh')}
                        </button>
                    </>
                }
            />

            <DashboardSection title={t('adminDashboard.keyFigures')} query={summary} plain>
                {summary.data && <KeyFigures summary={summary.data} />}
            </DashboardSection>

            <DashboardSection
                title={t('adminDashboard.courseStatus.title')}
                query={summary}
                isEmpty={summary.data?.courses.total === 0}
                emptyMessage={t('adminDashboard.courseStatus.empty')}
            >
                {summary.data && <CourseStatusChart courses={summary.data.courses} />}
            </DashboardSection>

            <div className="grid gap-6 xl:grid-cols-2">
                <DashboardSection
                    title={t('adminDashboard.courseSizes.title')}
                    query={courseStats}
                    isEmpty={courseStats.data?.sizeGroups.every(group => group.courseCount === 0)}
                    emptyMessage={t('adminDashboard.courseSizes.empty')}
                >
                    {courseStats.data && <CourseSizeChart groups={courseStats.data.sizeGroups} />}
                </DashboardSection>

                <DashboardSection title={t('adminDashboard.topCourses.title')} query={courseStats}>
                    {courseStats.data && <TopCoursesList courses={courseStats.data.topCourses} />}
                </DashboardSection>
            </div>

            <DashboardSection
                title={t('adminDashboard.trend.title')}
                query={trend}
                actions={<TrendRangeSelector value={range} onChange={setRange} />}
                isEmpty={isTrendEmpty}
                emptyMessage={t('adminDashboard.trend.empty')}
            >
                {trend.data && (
                    <div aria-busy={trend.isPlaceholderData} className={trend.isPlaceholderData ? 'opacity-50' : ''}>
                        <EnrollmentTrendChart trend={trend.data} />
                    </div>
                )}
            </DashboardSection>
        </PageContainer>
    )
}

function KeyFigures({ summary: { students, recordings, documents } }: { summary: DashboardSummary }) {
    const { t, i18n } = useTranslation()
    const language = i18n.language
    const ofActiveStudents = t('adminDashboard.figures.ofStudents', { count: students.total })

    return (
        <dl className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
            <StatCard
                label={t('adminDashboard.figures.enrolled')}
                value={formatCount(students.enrolled, language)}
                detail={ofActiveStudents}
                icon={UserCheck}
            />
            <StatCard
                label={t('adminDashboard.figures.notEnrolled')}
                value={formatCount(students.notEnrolled, language)}
                detail={ofActiveStudents}
                icon={UserX}
            />
            <StatCard
                label={t('adminDashboard.figures.recordingTime')}
                value={formatDuration(recordings.totalSeconds, language, t)}
                detail={recordings.count === 0
                    ? t('adminDashboard.figures.noRecordings')
                    : t('adminDashboard.figures.recordings', { count: recordings.count })}
                icon={Clock}
            />
            <StatCard
                label={t('adminDashboard.figures.documents')}
                value={formatCount(documents.count, language)}
                detail={documents.count === 0
                    ? t('adminDashboard.figures.noDocuments')
                    : t('adminDashboard.figures.documentSize', { size: formatBytes(documents.totalBytes, language) })}
                icon={FileText}
            />
        </dl>
    )
}
