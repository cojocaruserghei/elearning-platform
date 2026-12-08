import { apiClient } from '../../../lib/api-client'

import type { LiveNowResponse } from '../types'

export const liveNowApi = {
    get(): Promise<LiveNowResponse> {
        return apiClient.get<LiveNowResponse>('/api/me/live-now')
    },
}
