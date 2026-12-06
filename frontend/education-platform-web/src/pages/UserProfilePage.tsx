import { useQuery } from '@tanstack/react-query'
import { useCallback, useMemo } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useParams } from 'react-router-dom'

import { PageContainer } from '../components/ui/PageContainer'
import { useCurrentUser } from '../features/auth/hooks/use-current-user'
import { coursesApi } from '../features/courses/api/courses-api'
import { coursesQueryKeys } from '../features/courses/hooks/use-courses'
import { EnrollmentHistory } from '../features/profiles/components/EnrollmentHistory'
import { InviteToCourse } from '../features/profiles/components/InviteToCourse'
import { ProfileActions } from '../features/profiles/components/ProfileActions'
import { ProfileHeader } from '../features/profiles/components/ProfileHeader'
import { useUserProfile } from '../features/profiles/hooks/use-user-profile'
import { ApiError } from '../lib/api-client'

const OWN_COURSES = { pageNumber: 1, pageSize: 100 }

/**
 * `/users/:id` (014 US2, US3): the full view for Admins, the limited view for a teacher linked to the
 * student by an enrollment. Anyone else gets 404 "Profile not found".
 */
export function UserProfilePage() {
    const { t } = useTranslation()
    const { id = '' } = useParams<{ id: string }>()
    const { data: me } = useCurrentUser()
    const isAdmin = me?.roles.includes('Admin') ?? false
    const isTeacher = me?.roles.includes('Teacher') ?? false
    const { data: profile, isLoading, isError, error, refetch } = useUserProfile(id)

    // The teacher's own courses: which rows they manage, and where they can invite.
    const courses = useQuery({
        queryKey: coursesQueryKeys.list(OWN_COURSES),
        queryFn: () => coursesApi.getCourses(OWN_COURSES),
        enabled: isTeacher && !isAdmin,
    })
    const ownCourses = useMemo(
        () => (courses.data?.items ?? []).filter(course => course.teacherId === me?.id),
        [courses.data, me?.id],
    )
    const ownCourseIds = useMemo(() => new Set(ownCourses.map(course => course.id)), [ownCourses])
    const canManage = useCallback((courseId: string) => isAdmin || ownCourseIds.has(courseId), [isAdmin, ownCourseIds])

    const backLink = (
        <Link to={isAdmin ? '/users' : '/courses'} className="text-sm font-medium text-blue-700 hover:underline">
            {t('profile.backToUsers')}
        </Link>
    )

    if (isLoading) {
        return (
            <PageContainer>
                <div className="h-40 animate-pulse rounded-xl bg-slate-100" aria-busy="true" aria-label={t('common.loading')} />
            </PageContainer>
        )
    }

    if (isError && error instanceof ApiError && (error.status === 404 || error.status === 403)) {
        return (
            <PageContainer>
                <div className="rounded-xl border border-slate-200 bg-white p-8 text-center">
                    <h2 className="text-lg font-semibold text-slate-900">{t('profile.notFound')}</h2>
                    <p className="mt-4">{backLink}</p>
                </div>
            </PageContainer>
        )
    }

    if (isError || !profile) {
        return (
            <PageContainer>
                <div role="alert" className="rounded-lg border border-red-200 bg-red-50 p-4 text-sm text-red-700">
                    {t('users.profile.loadError')}
                    <button type="button" onClick={() => refetch()} className="ml-3 font-medium underline">
                        {t('common.retry')}
                    </button>
                </div>
            </PageContainer>
        )
    }

    const isStudent = profile.view === 'Limited' || profile.roles.includes('Student')
    const showAdminActions = isAdmin && profile.view === 'Full' && profile.id !== me?.id
    const showInvite = isTeacher && !isAdmin && isStudent

    return (
        <PageContainer>
            <div>{backLink}</div>

            <ProfileHeader profile={profile} />

            {showAdminActions && profile.view === 'Full' && <ProfileActions key={profile.roles.join()} profile={profile} />}

            {showInvite && <InviteToCourse studentId={profile.id} courses={ownCourses} />}

            {isStudent && <EnrollmentHistory userId={profile.id} userName={profile.displayName} canManage={canManage} />}
        </PageContainer>
    )
}
