import { useQueryClient } from '@tanstack/react-query'
import { useCallback, useEffect, useRef, useState } from 'react'

import { coursesQueryKeys } from '../../courses/hooks/use-courses'
import { materialsApi } from '../api/materials-api'
import { checkFile, isAbort, uploadErrorFrom } from '../file-rules'
import type { UploadError } from '../types'
import { materialsQueryKeys } from './use-materials'

/** At most two uploads at a time (contract, Materials staff item 4). */
export const MAX_PARALLEL_UPLOADS = 2

export type UploadStatus = 'waiting' | 'uploading' | 'error'

export interface UploadItem {
    id: string
    name: string
    size: number
    status: UploadStatus
    /** 0 to 1. */
    progress: number
    error: UploadError | null
}

let nextId = 0

/**
 * The upload queue of the Materials tab: client checks first, then two uploads at a time, each with its
 * own progress, cancel and error. A finished upload refreshes the list and its row disappears.
 */
export function useUploadQueue(courseId: string) {
    const queryClient = useQueryClient()
    const [items, setItems] = useState<UploadItem[]>([])
    const files = useRef(new Map<string, File>())
    const waiting = useRef<string[]>([])
    const controllers = useRef(new Map<string, AbortController>())
    const active = useRef(0)
    // The finally of a running upload starts the next one through this ref (pump can't call itself).
    const pumpRef = useRef<() => void>(() => {})

    const update = useCallback((id: string, patch: Partial<UploadItem>) => {
        setItems(list => list.map(item => (item.id === id ? { ...item, ...patch } : item)))
    }, [])

    const drop = useCallback((id: string) => {
        files.current.delete(id)
        setItems(list => list.filter(item => item.id !== id))
    }, [])

    const pump = useCallback(() => {
        while (active.current < MAX_PARALLEL_UPLOADS && waiting.current.length > 0) {
            const id = waiting.current.shift()!
            const file = files.current.get(id)

            if (!file) {
                continue
            }

            const controller = new AbortController()
            controllers.current.set(id, controller)
            active.current += 1
            update(id, { status: 'uploading', progress: 0 })

            materialsApi
                .uploadMaterial(courseId, file, {}, {
                    signal: controller.signal,
                    onProgress: (loaded, total) => update(id, { progress: total > 0 ? loaded / total : 0 }),
                })
                .then(async () => {
                    await queryClient.invalidateQueries({ queryKey: materialsQueryKeys.list(courseId) })
                    drop(id)
                })
                .catch((error: unknown) => {
                    if (isAbort(error)) {
                        drop(id)
                        return
                    }

                    const uploadError = uploadErrorFrom(error)
                    update(id, { status: 'error', error: uploadError })

                    if (uploadError.key === 'archived') {
                        void queryClient.invalidateQueries({ queryKey: coursesQueryKeys.detail(courseId) })
                    }

                    if (uploadError.key === 'quota') {
                        void queryClient.invalidateQueries({ queryKey: materialsQueryKeys.list(courseId) })
                    }
                })
                .finally(() => {
                    controllers.current.delete(id)
                    active.current -= 1
                    pumpRef.current()
                })
        }
    }, [courseId, drop, queryClient, update])

    useEffect(() => {
        pumpRef.current = pump
    }, [pump])

    const addFiles = useCallback((selected: Iterable<File>) => {
        const added: UploadItem[] = []

        for (const file of selected) {
            const id = `upload-${++nextId}`
            const error = checkFile(file)

            added.push({ id, name: file.name, size: file.size, status: error ? 'error' : 'waiting', progress: 0, error })

            if (!error) {
                files.current.set(id, file)
                waiting.current.push(id)
            }
        }

        setItems(list => [...list, ...added])
        pump()
    }, [pump])

    /** Cancels a waiting or running upload; dismisses a failed row. */
    const cancel = useCallback((id: string) => {
        waiting.current = waiting.current.filter(waitingId => waitingId !== id)
        const controller = controllers.current.get(id)

        if (controller) {
            controller.abort()
            return
        }

        drop(id)
    }, [drop])

    // Leaving the tab cancels what is still running and drops what is still waiting: without this, each
    // aborted upload's finally would start the next waiting file after the tab is gone.
    useEffect(() => {
        const running = controllers.current

        return () => {
            waiting.current = []
            pumpRef.current = () => {}
            running.forEach(controller => controller.abort())
        }
    }, [])

    return { items, addFiles, cancel }
}
