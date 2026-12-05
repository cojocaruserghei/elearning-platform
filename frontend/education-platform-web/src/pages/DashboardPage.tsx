
import {
    ArrowUpRight,
    BookOpen,
    CalendarDays,
    Clock,
    Mail,
    Video,
} from 'lucide-react'
import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'

import { PageContainer } from '../components/ui/PageContainer'
import { PageHeader } from '../components/ui/PageHeader'
import { useMyInvitations } from '../features/invitations/hooks/use-my-invitations'

export function DashboardPage() {
    const { t } = useTranslation()
    const { data: invitations } = useMyInvitations()
    const invitationCount = invitations?.length ?? 0

    const stats = [
        {
            id: 'enrolledCourses',
            label: t('dashboard.enrolledCourses'),
            value: '8',
            icon: BookOpen,
        },
        {
            id: 'upcomingClasses',
            label: t('dashboard.upcomingClasses'),
            value: '3',
            icon: Video,
        },
        {
            id: 'learningHours',
            label: t('dashboard.learningHours'),
            value: '24.5',
            icon: Clock,
        },
        {
            id: 'completedCourses',
            label: t('dashboard.completedCourses'),
            value: '2',
            icon: CalendarDays,
        },
    ]

    return (
        <PageContainer>
            <PageHeader
                title={t('dashboard.title')}
                description={t('dashboard.subtitle')}
            />

            {/* 008 US3: only Students ask, so only they can see this. */}
            {invitationCount > 0 && (
                <Link
                    to="/invitations"
                    className="flex items-center gap-4 rounded-xl border border-indigo-200 bg-indigo-50 p-5 hover:bg-indigo-100"
                >
                    <div className="rounded-lg bg-white p-2 text-indigo-600">
                        <Mail size={20} aria-hidden="true" />
                    </div>
                    <div className="flex-1">
                        <p className="font-semibold text-indigo-900">
                            {t('invitations.dashboard.title', { count: invitationCount })}
                        </p>
                        <p className="text-sm text-indigo-800">{t('invitations.dashboard.description')}</p>
                    </div>
                    <ArrowUpRight size={18} aria-hidden="true" className="text-indigo-600" />
                </Link>
            )}

            <section className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
                {stats.map(({ id, label, value, icon: Icon }) => (
                    <div
                        key={id}
                        className="rounded-xl border border-slate-200 bg-white p-5"
                    >
                        <div className="flex items-center justify-between">
              <span className="text-sm font-medium text-slate-500">
                {label}
              </span>

                            <div className="rounded-lg bg-indigo-50 p-2 text-indigo-600">
                                <Icon size={19} />
                            </div>
                        </div>

                        <p className="mt-4 text-3xl font-bold text-slate-900">
                            {value}
                        </p>
                    </div>
                ))}
            </section>

            <section className="grid gap-6 xl:grid-cols-3">
                <div className="rounded-xl border border-slate-200 bg-white p-6 xl:col-span-2">
                    <div className="flex items-center justify-between">
                        <h3 className="font-semibold text-slate-900">
                            {t('dashboard.upcomingLiveClasses')}
                        </h3>

                        <Link
                            to="/schedule"
                            className="flex items-center gap-1 text-sm font-medium text-indigo-600 hover:text-indigo-700"
                        >
                            {t('navigation.schedule')}
                            <ArrowUpRight size={16} />
                        </Link>
                    </div>

                    <div className="mt-8 rounded-lg border border-dashed border-slate-300 p-8 text-center">
                        <CalendarDays size={28} className="mx-auto text-slate-400" />

                        <p className="mt-3 text-sm font-medium text-slate-700">
                            {t('dashboard.noUpcomingClasses')}
                        </p>

                        <p className="mt-1 text-xs text-slate-500">
                            {t('dashboard.emptyClassesDescription')}
                        </p>
                    </div>
                </div>

                <div className="rounded-xl border border-slate-200 bg-white p-6">
                    <h3 className="font-semibold text-slate-900">
                        {t('dashboard.continueLearning')}
                    </h3>

                    <div className="mt-8 rounded-lg bg-slate-50 p-5 text-center">
                        <BookOpen size={28} className="mx-auto text-slate-400" />

                        <p className="mt-3 text-sm font-medium text-slate-700">
                            {t('dashboard.noCourses')}
                        </p>

                        <p className="mt-1 text-xs text-slate-500">
                            {t('dashboard.emptyCoursesDescription')}
                        </p>
                    </div>
                </div>
            </section>
        </PageContainer>
    )
}
