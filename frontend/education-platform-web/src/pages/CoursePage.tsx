import { useTranslation } from 'react-i18next'
import { Link, useParams } from 'react-router-dom'

import { PageContainer } from '../components/ui/PageContainer'
import { CourseCover } from '../features/course-covers/components/CourseCover'
import { CourseManagementView } from '../features/courses/components/CourseManagementView'
import { CourseStudentView } from '../features/courses/components/CourseStudentView'
import { canManageCourse } from '../features/courses/course-actions'
import { useCourse } from '../features/courses/hooks/use-courses'
import { useCourseViewer } from '../features/courses/hooks/use-course-viewer'
import { ApiError } from '../lib/api-client'

/**
 * `/courses/:id`: the management view for the owner or an Admin, the student view for everyone else
 * (007 research R9, R10). The student view draws its own cover: the banner, or the side-column cover for a
 * Student with an Active enrollment (021 research R6). The backend still decides who may read and change
 * the course.
 */
export function CoursePage() {
    const { t } = useTranslation()
    const { id = '' } = useParams<{ id: string }>()
    const { data: course, isLoading, isError, error, refetch } = useCourse(id)
    const viewerState = useCourseViewer()

    if (isLoading || viewerState.isLoading) {
        return (
            <PageContainer>
                <div className="space-y-4" aria-busy="true" aria-label={t('common.loading')}>
                    <div className="h-8 w-1/2 animate-pulse rounded bg-slate-100" />
                    <div className="h-10 animate-pulse rounded bg-slate-100" />
                    <div className="h-48 animate-pulse rounded-xl bg-slate-100" />
                </div>
            </PageContainer>
        )
    }

    if (isError && error instanceof ApiError && (error.status === 404 || error.status === 403)) {
        return (
            <PageContainer>
                <div className="rounded-xl border border-slate-200 bg-white p-8 text-center">
                    <p className="font-medium text-slate-900">{t('courses.notFound')}</p>
                    <Link to="/courses" className="mt-4 inline-block text-sm font-medium text-blue-700 hover:underline">
                        {t('courses.backToCourses')}
                    </Link>
                </div>
            </PageContainer>
        )
    }

    if (isError || !course || viewerState.isError || !viewerState.viewer) {
        return (
            <PageContainer>
                <div className="rounded-xl border border-red-200 bg-red-50 p-6">
                    <p className="font-medium text-red-800">{t('common.error')}</p>
                    <p className="mt-1 text-sm text-red-700">{t('common.unexpectedError')}</p>
                    <button
                        type="button"
                        onClick={() => refetch()}
                        className="mt-4 rounded-lg bg-red-700 px-4 py-2 text-sm font-medium text-white hover:bg-red-800"
                    >
                        {t('common.retry')}
                    </button>
                </div>
            </PageContainer>
        )
    }

    if (!canManageCourse(course, viewerState.viewer)) {
        return (
            <PageContainer>
                <CourseStudentView course={course} />
            </PageContainer>
        )
    }

    return (
        <PageContainer>
            {/* 019 FR-009: the banner above the header. */}
            <CourseCover
                url={course.coverBannerUrl}
                title={course.title}
                size="banner"
                className="mb-6 max-h-72 rounded-xl"
            />
            <CourseManagementView course={course} viewer={viewerState.viewer} />
        </PageContainer>
    )
}
