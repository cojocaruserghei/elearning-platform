import { apiClient } from '../../../lib/api-client'
import type {CurrentUser} from "../types.ts";

export const currentUserApi = {
    getCurrentUser(): Promise<CurrentUser> {
        return apiClient.get<CurrentUser>('/api/identity/me')
    },
}
