import { useTranslation } from 'react-i18next'

import { isSameDay, toDateKey } from '../calendar'
import type { MySession } from '../types'
import { SessionEntry } from './SessionEntry'

/** A day cell lists this many sessions, then "+n more" (contracts/schedule-page.md, Month view). */
const MAX_PER_DAY = 3

interface MonthViewProps {
    /** 42 local midnights. */
    days: Date[]
    /** The month on screen; days outside it are dimmed. */
    month: number
    today: Date
    sessionsByDay: Map<string, MySession[]>
    showTeaching: boolean
    onOpenSession: (session: MySession) => void
    /** "+n more": opens that day in the week view. */
    onOpenDay: (day: Date) => void
}

/** A 6-week grid starting on the language's first day of the week (research R4). */
export function MonthView({ days, month, today, sessionsByDay, showTeaching, onOpenSession, onOpenDay }: MonthViewProps) {
    const { t, i18n } = useTranslation()
    const language = i18n.resolvedLanguage ?? i18n.language
    const weekdayFormat = new Intl.DateTimeFormat(language, { weekday: 'short' })
    const longDateFormat = new Intl.DateTimeFormat(language, { dateStyle: 'full' })

    return (
        <div className="overflow-hidden rounded-xl border border-slate-200 bg-white">
            <div className="grid grid-cols-7 border-b border-slate-200 bg-slate-50">
                {days.slice(0, 7).map(day => (
                    <div key={day.getDay()} className="px-2 py-2 text-center text-xs font-medium uppercase text-slate-500">
                        {weekdayFormat.format(day)}
                    </div>
                ))}
            </div>

            <ul className="grid grid-cols-7">
                {days.map(day => {
                    const sessions = sessionsByDay.get(toDateKey(day)) ?? []
                    const hidden = sessions.length - MAX_PER_DAY
                    const outside = day.getMonth() !== month
                    const isToday = isSameDay(day, today)

                    return (
                        <li
                            key={toDateKey(day)}
                            aria-label={longDateFormat.format(day)}
                            className={`min-h-28 min-w-0 border-b border-r border-slate-100 p-1 ${outside ? 'bg-slate-50/70' : ''}`}
                        >
                            <span
                                aria-current={isToday ? 'date' : undefined}
                                className={`mb-1 inline-flex size-6 items-center justify-center rounded-full text-xs ${isToday ? 'bg-indigo-600 font-semibold text-white' : outside ? 'text-slate-400' : 'text-slate-700'}`}
                            >
                                {day.getDate()}
                            </span>

                            <div className={`space-y-1 ${outside ? 'opacity-60' : ''}`}>
                                {sessions.slice(0, MAX_PER_DAY).map(session => (
                                    <SessionEntry
                                        key={session.id}
                                        session={session}
                                        variant="month"
                                        showTeaching={showTeaching}
                                        onOpen={onOpenSession}
                                    />
                                ))}

                                {hidden > 0 && (
                                    <button
                                        type="button"
                                        onClick={() => onOpenDay(day)}
                                        className="w-full rounded px-1 text-left text-xs font-medium text-indigo-700 hover:bg-indigo-50 focus:outline-none focus-visible:ring-2 focus-visible:ring-indigo-500"
                                    >
                                        {t('schedule.more', { count: hidden })}
                                    </button>
                                )}
                            </div>
                        </li>
                    )
                })}
            </ul>
        </div>
    )
}
