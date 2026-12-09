import { CalendarDays, UserRound } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { MarkdownPreview } from '../../../components/ui/MarkdownContent'
import { CourseCover } from '../../course-covers/components/CourseCover'
import { formatSessionTime } from '../format'
import type { CatalogCourseItem } from '../types'

interface CatalogCourseCardProps {
    course: CatalogCourseItem
}

export function CatalogCourseCard({ course }: CatalogCourseCardProps) {
    const { t, i18n } = useTranslation()

    return (
        <article className="relative flex h-full flex-col overflow-hidden rounded-xl border border-slate-200 bg-white p-5 shadow-sm transition focus-within:ring-2 focus-within:ring-indigo-500 hover:border-indigo-300 hover:shadow-md">
            {/* 019 FR-009: the cover, edge to edge above the title; the title link stays the card's name. */}
            {/* The wrapper bleeds past the card's padding; a block with negative margins grows to fill it. */}
            <div className="-mx-5 -mt-5 mb-4">
                <CourseCover url={course.coverUrl} title={course.title} />
            </div>

            <h3 className="font-semibold text-slate-900">
                <Link
                    to={`/catalog/${course.id}`}
                    className="after:absolute after:inset-0 focus:outline-none"
                >
                    {course.title}
                </Link>
            </h3>

            <p className="mt-2 flex items-center gap-1.5 text-sm text-slate-600">
                <UserRound size={15} aria-hidden="true" className="text-slate-400" />
                <span className="sr-only">{t('catalog.teacher')}: </span>
                {course.teacherDisplayName}
            </p>

            <p className="mt-3 line-clamp-3 min-h-12 flex-1 text-sm text-slate-500">
                {course.excerpt
                    ? <MarkdownPreview>{course.excerpt}</MarkdownPreview>
                    : t('catalog.noDescription')}
            </p>

            <div className="mt-5 border-t border-slate-100 pt-4 text-sm">
                {course.nextSessionStartsAt ? (
                    <p className="flex items-start gap-1.5 text-slate-700">
                        <CalendarDays size={15} aria-hidden="true" className="mt-0.5 shrink-0 text-indigo-500" />
                        <span>
                            {t('catalog.nextSession', {
                                date: formatSessionTime(course.nextSessionStartsAt, i18n.language),
                            })}
                            <span className="block text-xs text-slate-500">
                                {t('catalog.upcomingSessions', { count: course.upcomingSessionCount })}
                            </span>
                        </span>
                    </p>
                ) : (
                    <p className="text-slate-500">{t('catalog.noSessionsPlanned')}</p>
                )}
            </div>
        </article>
    )
}
