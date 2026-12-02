
import { tokenStorage } from '../features/auth/token-storage'

const API_BASE_URL =
    import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5000'

interface ApiRequestOptions extends Omit<RequestInit, 'body'> {
    body?: unknown
}

export class ApiError extends Error {
    public readonly status: number
    public readonly responseBody?: unknown

    constructor(
        message: string,
        status: number,
        responseBody?: unknown,
    ) {
        super(message)

        this.name = 'ApiError'
        this.status = status
        this.responseBody = responseBody
    }
}

async function request<T>(
    path: string,
    options: ApiRequestOptions = {},
): Promise<T> {
    const headers = new Headers(options.headers)
    const accessToken = tokenStorage.getAccessToken()

    if (options.body !== undefined) {
        headers.set('Content-Type', 'application/json')
    }

    if (accessToken) {
        headers.set('Authorization', `Bearer ${accessToken}`)
    }

    const response = await fetch(`${API_BASE_URL}${path}`, {
        ...options,
        headers,
        body:
            options.body === undefined
                ? undefined
                : JSON.stringify(options.body),
    })

    if (!response.ok) {
        const responseBody = await response.json().catch(() => undefined)

        throw new ApiError(
            `API request failed with status ${response.status}`,
            response.status,
            responseBody,
        )
    }

    if (response.status === 204) {
        return undefined as T
    }

    return response.json() as Promise<T>
}

export const apiClient = {
    get: <T>(path: string) => request<T>(path),

    post: <T>(path: string, body?: unknown) =>
        request<T>(path, {
            method: 'POST',
            body,
        }),

    put: <T>(path: string, body?: unknown) =>
        request<T>(path, {
            method: 'PUT',
            body,
        }),

    patch: <T>(path: string, body?: unknown) =>
        request<T>(path, {
            method: 'PATCH',
            body,
        }),

    delete: <T>(path: string) =>
        request<T>(path, {
            method: 'DELETE',
        }),
}
