import { useEffect, useRef } from 'react'
import { useTranslation } from 'react-i18next'

import { MINUTES_PER_DAY, drawnSpan, isSameDay, toDateKey } from '../calendar'
import type { DaySegment } from '../calendar'
import type { MySession } from '../types'
import { SessionEntry } from './SessionEntry'

const HOUR_PX = 48
const DAY_PX = 24 * HOUR_PX
const DEFAULT_SCROLL_MINUTE = 7 * 60
const HOURS = Array.from({ length: 24 }, (_, hour) => hour)

interface WeekViewProps {
    /** 7 local midnights, or 1 on a narrow screen. */
    days: Date[]
    segments: DaySegment[]
    /** The time of the last fetch: places the "now" line (research R6). */
    now: Date
    showTeaching: boolean
    onOpenSession: (session: MySession) => void
}

function minutesToPx(minutes: number): number {
    return (minutes / 60) * HOUR_PX
}

/**
 * A 24-hour time grid (research R6). Sessions that cross midnight are cut into one block per day, and
 * blocks that overlap share their column's width.
 */
export function WeekView({ days, segments, now, showTeaching, onOpenSession }: WeekViewProps) {
    const { i18n } = useTranslation()
    const language = i18n.resolvedLanguage ?? i18n.language
    const scrollRef = useRef<HTMLDivElement>(null)
    const dayFormat = new Intl.DateTimeFormat(language, { weekday: 'short', day: 'numeric' })
    const hourFormat = new Intl.DateTimeFormat(language, { hour: 'numeric' })
    const rangeKey = toDateKey(days[0])
    const firstMinute = segments.reduce((earliest, segment) => Math.min(earliest, segment.startMinute), DEFAULT_SCROLL_MINUTE)

    // Scroll to 07:00, or to the first session when it is earlier, whenever the range changes.
    useEffect(() => {
        if (scrollRef.current) {
            scrollRef.current.scrollTop = minutesToPx(firstMinute)
        }
    }, [rangeKey, firstMinute])

    const nowMinute = now.getHours() * 60 + now.getMinutes()

    return (
        <div className="overflow-hidden rounded-xl border border-slate-200 bg-white">
            <div className="flex border-b border-slate-200 bg-slate-50">
                <div className="w-14 shrink-0" />
                {days.map(day => {
                    const isToday = isSameDay(day, now)

                    return (
                        <div
                            key={toDateKey(day)}
                            aria-current={isToday ? 'date' : undefined}
                            className={`min-w-0 flex-1 px-1 py-2 text-center text-xs font-medium ${isToday ? 'text-indigo-700' : 'text-slate-600'}`}
                        >
                            {dayFormat.format(day)}
                        </div>
                    )
                })}
            </div>

            <div ref={scrollRef} className="max-h-[70vh] overflow-y-auto">
                <div className="relative flex" style={{ height: DAY_PX }}>
                    <div className="w-14 shrink-0" aria-hidden="true">
                        {HOURS.map(hour => (
                            <div key={hour} className="relative text-right text-[10px] text-slate-400" style={{ height: HOUR_PX }}>
                                {hour > 0 && (
                                    <span className="absolute -top-2 right-2">
                                        {hourFormat.format(new Date(2000, 0, 1, hour))}
                                    </span>
                                )}
                            </div>
                        ))}
                    </div>

                    {days.map(day => {
                        const daySegments = segments.filter(segment => isSameDay(segment.day, day))

                        return (
                            <div key={toDateKey(day)} className="relative min-w-0 flex-1 border-l border-slate-100">
                                {HOURS.map(hour => (
                                    <div key={hour} className="border-b border-slate-100" style={{ height: HOUR_PX }} />
                                ))}

                                {daySegments.map(segment => {
                                    const { top, bottom } = drawnSpan(segment)
                                    const width = 100 / segment.columns

                                    return (
                                        <SessionEntry
                                            key={`${segment.session.id}-${toDateKey(segment.day)}`}
                                            session={segment.session}
                                            variant="block"
                                            showTeaching={showTeaching}
                                            onOpen={onOpenSession}
                                            continuesBefore={segment.continuesBefore}
                                            continuesAfter={segment.continuesAfter}
                                            style={{
                                                top: minutesToPx(top),
                                                height: minutesToPx(bottom - top) - 2,
                                                left: `calc(${segment.column * width}% + 2px)`,
                                                width: `calc(${width}% - 4px)`,
                                            }}
                                        />
                                    )
                                })}

                                {isSameDay(day, now) && nowMinute < MINUTES_PER_DAY && (
                                    <div
                                        aria-hidden="true"
                                        className="pointer-events-none absolute inset-x-0 z-10 border-t-2 border-red-500"
                                        style={{ top: minutesToPx(nowMinute) }}
                                    >
                                        <span className="absolute -left-1 -top-1.5 size-2.5 rounded-full bg-red-500" />
                                    </div>
                                )}
                            </div>
                        )
                    })}
                </div>
            </div>
        </div>
    )
}
