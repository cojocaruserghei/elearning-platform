import { CalendarDays, Folder, HelpCircle, Video } from 'lucide-react'
import type { LucideIcon } from 'lucide-react'
import { useEffect, useRef } from 'react'
import { useTranslation } from 'react-i18next'
import { useSearchParams } from 'react-router-dom'

import { FaqSection } from '../../../faq/components/FaqSection'
import { MaterialsSection } from '../../../materials/components/MaterialsSection'
import { RecordingsSection } from '../../../recordings/components/RecordingsSection'
import {
    DEFAULT_ENROLLED_COURSE_TAB,
    ENROLLED_COURSE_TABS,
    parseEnrolledCourseTab,
    type CourseCounts,
    type EnrolledCourseTab,
} from '../../enrolled-course'
import { useTabParam } from '../../hooks/use-tab-param'
import { SessionsOverview } from './SessionsOverview'

const ICONS: Record<EnrolledCourseTab, LucideIcon> = {
    overview: CalendarDays,
    materials: Folder,
    recordings: Video,
    faq: HelpCircle,
}

function tabCount(tab: EnrolledCourseTab, counts: CourseCounts): number | null {
    if (tab === 'materials') return counts.materials
    if (tab === 'recordings') return counts.recordings
    if (tab === 'faq') return counts.faq
    return null
}

/**
 * Overview, Materials, Recordings and FAQ in one card, kept in `?tab=` (021 FR-006–FR-010, research R2,
 * R3). Only the selected panel is mounted; the queries stay cached, so switching tabs does not refetch.
 */
export function EnrolledCourseTabs({ courseId, counts }: { courseId: string; counts: CourseCounts }) {
    const { t } = useTranslation()
    const [searchParams] = useSearchParams()
    const { active, select, onKeyDown, tabRef } = useTabParam({
        tabs: ENROLLED_COURSE_TABS,
        parse: parseEnrolledCourseTab,
        defaultTab: DEFAULT_ENROLLED_COURSE_TAB,
    })
    const card = useRef<HTMLElement>(null)

    // A link that names a tab (a notification, the recording page) brings the card into view once.
    const linkedTab = useRef(searchParams.has('tab'))
    useEffect(() => {
        if (linkedTab.current) {
            linkedTab.current = false
            card.current?.scrollIntoView?.({ block: 'start' })
        }
    }, [])

    return (
        <section ref={card} className="scroll-mt-20 rounded-xl border border-slate-200 bg-white p-5 shadow-sm sm:p-6">
            <div
                role="tablist"
                aria-label={t('courses.enrolled.tabsLabel')}
                className="flex gap-1 overflow-x-auto overflow-y-hidden border-b border-slate-200"
            >
                {ENROLLED_COURSE_TABS.map(tab => {
                    const selected = tab === active
                    const count = tabCount(tab, counts)
                    const Icon = ICONS[tab]

                    return (
                        <button
                            key={tab}
                            ref={tabRef(tab)}
                            type="button"
                            role="tab"
                            id={`enrolled-tab-${tab}`}
                            aria-selected={selected}
                            // Only the active panel is mounted, so only its tab may name it.
                            aria-controls={selected ? `enrolled-panel-${tab}` : undefined}
                            tabIndex={selected ? 0 : -1}
                            onClick={() => select(tab)}
                            onKeyDown={onKeyDown}
                            className={`-mb-px inline-flex items-center gap-2 border-b-2 px-3 py-2 text-sm font-medium whitespace-nowrap ${selected
                                ? 'border-blue-600 text-blue-700'
                                : 'border-transparent text-slate-500 hover:text-slate-700'}`}
                        >
                            <Icon aria-hidden="true" className="size-4" />
                            {t(`courses.enrolled.tabs.${tab}`)}
                            {count !== null && (
                                <span className="rounded-full bg-slate-100 px-2 py-0.5 text-xs text-slate-600 tabular-nums">
                                    {count}
                                </span>
                            )}
                        </button>
                    )
                })}
            </div>

            <div
                role="tabpanel"
                id={`enrolled-panel-${active}`}
                aria-labelledby={`enrolled-tab-${active}`}
                tabIndex={0}
                className="pt-4"
            >
                {active === 'overview' && <SessionsOverview courseId={courseId} asTab />}
                {active === 'materials' && <MaterialsSection courseId={courseId} asTab />}
                {active === 'recordings' && <RecordingsSection courseId={courseId} asTab />}
                {active === 'faq' && <FaqSection courseId={courseId} asTab />}
            </div>
        </section>
    )
}
