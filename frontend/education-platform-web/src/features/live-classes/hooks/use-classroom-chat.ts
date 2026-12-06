import { useCallback, useEffect, useRef, useState } from 'react'

import { ApiError } from '../../../lib/api-client'
import { liveClassesApi } from '../api/live-classes-api'
import type { ClassroomMessage } from '../types'

export const CHAT_PAGE_SIZE = 50
export const CHAT_POLL_MS = 3_000

export type ChatStatus = 'loading' | 'ready' | 'ended' | 'forbidden'

function lastPage(totalCount: number): number {
    return Math.max(1, Math.ceil(totalCount / CHAT_PAGE_SIZE))
}

/** Messages by id, in send order (contracts/classroom-watch-api.md "Chat while watching"). */
export function mergeMessages(current: ClassroomMessage[], incoming: ClassroomMessage[]): ClassroomMessage[] {
    if (incoming.length === 0) {
        return current
    }

    const byId = new Map(current.map(message => [message.id, message]))

    for (const message of incoming) {
        byId.set(message.id, message)
    }

    return [...byId.values()].sort((a, b) => {
        const order = Date.parse(a.sentAt) - Date.parse(b.sentAt)
        return order !== 0 ? order : a.id.localeCompare(b.id)
    })
}

function stopStatus(error: unknown): ChatStatus | null {
    if (error instanceof ApiError) {
        if (error.status === 404 || error.status === 409) return 'ended'
        if (error.status === 403) return 'forbidden'
    }

    return null
}

/**
 * The read-only chat of the view-only screen (016 research R5). It reads the existing history endpoint,
 * never the classroom hub, so the Admin is never added to presence. The endpoint is oldest first: open
 * at the last page, poll it every 3 s while the tab is visible, follow new pages and load earlier pages on
 * request. 404 and 409 stop with "ended", 403 with "forbidden" (research R4 "Losing access while watching").
 */
export function useClassroomChat(classroomId: string, enabled: boolean) {
    const [messages, setMessages] = useState<ClassroomMessage[]>([])
    const [status, setStatus] = useState<ChatStatus>('loading')
    const [earliestPage, setEarliestPage] = useState<number | null>(null)
    const [isLoadingEarlier, setIsLoadingEarlier] = useState(false)
    const stoppedRef = useRef(false)

    const stop = useCallback((next: ChatStatus) => {
        stoppedRef.current = true
        setStatus(next)
    }, [])

    useEffect(() => {
        if (!enabled) {
            return
        }

        let cancelled = false
        let timer: number | undefined
        let currentLast = 1
        stoppedRef.current = false

        const fetchPage = (pageNumber: number) =>
            liveClassesApi.listClassroomMessages(classroomId, pageNumber, CHAT_PAGE_SIZE)

        const handleError = (error: unknown) => {
            const next = stopStatus(error)

            if (next && !cancelled) {
                stop(next)
            }
        }

        const schedule = () => {
            if (!cancelled && !stoppedRef.current) {
                timer = window.setTimeout(poll, CHAT_POLL_MS)
            }
        }

        const poll = async () => {
            if (document.visibilityState === 'hidden') {
                schedule()
                return
            }

            try {
                const page = await fetchPage(currentLast)

                if (cancelled) return

                setMessages(current => mergeMessages(current, page.items))

                // A new page started since the last poll: load it and make it the current last page.
                const newLast = lastPage(page.totalCount)

                for (let pageNumber = currentLast + 1; pageNumber <= newLast; pageNumber++) {
                    const next = await fetchPage(pageNumber)

                    if (cancelled) return

                    setMessages(current => mergeMessages(current, next.items))
                    currentLast = pageNumber
                }
            } catch (error) {
                handleError(error)
            }

            schedule()
        }

        const open = async () => {
            try {
                const first = await fetchPage(1)

                if (cancelled) return

                currentLast = lastPage(first.totalCount)
                const last = currentLast === 1 ? first : await fetchPage(currentLast)

                if (cancelled) return

                setMessages(current => mergeMessages(current, last.items))
                setEarliestPage(currentLast)
                setStatus('ready')
                schedule()
            } catch (error) {
                handleError(error)

                if (!stoppedRef.current) {
                    // A passing failure: try the whole opening again on the next tick.
                    timer = window.setTimeout(() => void open(), CHAT_POLL_MS)
                }
            }
        }

        void open()

        return () => {
            cancelled = true
            window.clearTimeout(timer)
        }
    }, [classroomId, enabled, stop])

    const hasEarlier = earliestPage !== null && earliestPage > 1

    const loadEarlier = useCallback(async () => {
        if (earliestPage === null || earliestPage <= 1 || isLoadingEarlier || stoppedRef.current) {
            return
        }

        setIsLoadingEarlier(true)

        try {
            const page = await liveClassesApi.listClassroomMessages(classroomId, earliestPage - 1, CHAT_PAGE_SIZE)
            setMessages(current => mergeMessages(current, page.items))
            setEarliestPage(earliestPage - 1)
        } catch (error) {
            const next = stopStatus(error)

            if (next) {
                stop(next)
            }
        } finally {
            setIsLoadingEarlier(false)
        }
    }, [classroomId, earliestPage, isLoadingEarlier, stop])

    return { messages, status, hasEarlier, isLoadingEarlier, loadEarlier }
}
