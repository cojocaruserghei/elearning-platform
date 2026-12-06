import { apiClient } from '../../../lib/api-client'
import type { CourseRecordingsResponse, RecordingChat, RecordingDetail, RecordingPlayback } from '../types'

const recording = (recordingId: string) => `/api/recordings/${encodeURIComponent(recordingId)}`

export const recordingsApi = {
    /** Readers only; others get 404 (research R10). */
    getCourseRecordings(courseId: string): Promise<CourseRecordingsResponse> {
        return apiClient.get<CourseRecordingsResponse>(`/api/courses/${encodeURIComponent(courseId)}/recordings`)
    },

    getRecording(recordingId: string): Promise<RecordingDetail> {
        return apiClient.get<RecordingDetail>(recording(recordingId))
    },

    /** A playlist link valid for at most 10 minutes (research R7). */
    getPlayback(recordingId: string): Promise<RecordingPlayback> {
        return apiClient.get<RecordingPlayback>(`${recording(recordingId)}/playback`)
    },

    getChat(recordingId: string): Promise<RecordingChat> {
        return apiClient.get<RecordingChat>(`${recording(recordingId)}/chat`)
    },

    /** Admins only (US3); Ready or Failed recordings. The files are deleted in the background. */
    deleteRecording(recordingId: string): Promise<void> {
        return apiClient.delete<void>(recording(recordingId))
    },
}
