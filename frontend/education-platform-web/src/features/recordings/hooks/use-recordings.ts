import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

import { recordingsApi } from '../api/recordings-api'
import type { CourseRecordingsResponse } from '../types'

export const recordingsQueryKeys = {
    all: ['recordings'] as const,

    course: (courseId: string) => [...recordingsQueryKeys.all, 'course', courseId] as const,

    detail: (recordingId: string) => [...recordingsQueryKeys.all, 'detail', recordingId] as const,

    playback: (recordingId: string) => [...recordingsQueryKeys.all, 'playback', recordingId] as const,

    chat: (recordingId: string) => [...recordingsQueryKeys.all, 'chat', recordingId] as const,
}

export const IN_PROGRESS_POLL_MS = 30_000

/** True while a recording is being made or processed; the list then refetches every 30 seconds. */
export function hasInProgress(data: CourseRecordingsResponse | undefined): boolean {
    return data?.recordings.some(item => item.status === 'Recording' || item.status === 'Processing') ?? false
}

export function useCourseRecordings(courseId: string) {
    return useQuery({
        queryKey: recordingsQueryKeys.course(courseId),
        queryFn: () => recordingsApi.getCourseRecordings(courseId),
        enabled: Boolean(courseId),
        refetchInterval: query => (hasInProgress(query.state.data) ? IN_PROGRESS_POLL_MS : false),
    })
}

export function useRecording(recordingId: string) {
    return useQuery({
        queryKey: recordingsQueryKeys.detail(recordingId),
        queryFn: () => recordingsApi.getRecording(recordingId),
        enabled: Boolean(recordingId),
        retry: false,
    })
}

/**
 * The playback link. Never served from the cache: the link expires, so every mount asks again, and the
 * player refreshes it itself on a 401 or 403.
 */
export function useRecordingPlayback(recordingId: string, enabled: boolean) {
    return useQuery({
        queryKey: recordingsQueryKeys.playback(recordingId),
        queryFn: () => recordingsApi.getPlayback(recordingId),
        enabled: enabled && Boolean(recordingId),
        staleTime: 0,
        gcTime: 0,
        retry: false,
        refetchOnWindowFocus: false,
    })
}

export function useRecordingChat(recordingId: string, enabled: boolean) {
    return useQuery({
        queryKey: recordingsQueryKeys.chat(recordingId),
        queryFn: () => recordingsApi.getChat(recordingId),
        enabled: enabled && Boolean(recordingId),
    })
}

/** Admin deletion (US3). The list refetches either way, so a row that changed meanwhile shows its state. */
export function useDeleteRecording(courseId: string) {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: (recordingId: string) => recordingsApi.deleteRecording(recordingId),
        onSettled: () => queryClient.invalidateQueries({ queryKey: recordingsQueryKeys.course(courseId) }),
    })
}
