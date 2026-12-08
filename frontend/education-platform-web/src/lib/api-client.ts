
import { tokenStorage } from '../features/auth/token-storage'
import type { TokenResponse } from '../features/auth/types'

// Empty means the page's own origin: the Vite dev server forwards /api and /hubs to the API, so the same
// build works on localhost and through the local-network HTTPS proxy (docs/local-network.md).
const API_BASE_URL: string = import.meta.env.VITE_API_BASE_URL ?? ''

/** The API origin, for clients that don't go through `request` (the classroom hub, 017). */
export const apiBaseUrl: string = API_BASE_URL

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

// Share one refresh operation between concurrent failed requests.
let refreshPromise: Promise<string | null> | null = null

// The refresh token is an HttpOnly cookie sent only to /api/identity (005 FR-006b), so scripts never see it:
// a refresh is attempted whenever a request that carried an access token gets 401.
// 023: also called once by the Google completion page, right after the API set the cookie.
export async function refreshAccessToken(): Promise<string | null> {
    if (!refreshPromise) {
        refreshPromise = (async () => {
            try {
                const response = await fetch(
                    `${API_BASE_URL}/api/identity/refresh`,
                    {
                        method: 'POST',
                        credentials: 'include',
                    },
                )

                if (!response.ok) {
                    if (response.status === 401 ||
                        response.status === 400) {
                        tokenStorage.clear()
                    }

                    return null
                }

                const tokens = await response.json() as TokenResponse

                tokenStorage.save(tokens)

                return tokens.accessToken
            } catch {
                // A network failure does not necessarily mean
                // that the refresh token is invalid.
                return null
            } finally {
                refreshPromise = null
            }
        })()
    }

    return refreshPromise
}

async function sendRequest(
    path: string,
    options: ApiRequestOptions,
    accessToken: string | null,
): Promise<Response> {
    const headers = new Headers(options.headers)

    if (options.body !== undefined) {
        headers.set('Content-Type', 'application/json')
    }

    if (accessToken) {
        headers.set('Authorization', `Bearer ${accessToken}`)
    } else {
        headers.delete('Authorization')
    }

    return fetch(`${API_BASE_URL}${path}`, {
        ...options,
        // Sign-in, refresh and logout set or read the refresh cookie, also when the API is on another origin.
        credentials: 'include',
        headers,
        body:
            options.body === undefined
                ? undefined
                : JSON.stringify(options.body),
    })
}

async function request<T>(
    path: string,
    options: ApiRequestOptions = {},
): Promise<T> {
    let accessToken = tokenStorage.getAccessToken()

    let response = await sendRequest(
        path,
        options,
        accessToken,
    )

    const isIdentityEndpoint = path.startsWith('/api/identity/')

    if (
        response.status === 401 &&
        !isIdentityEndpoint &&
        accessToken
    ) {
        accessToken = await refreshAccessToken()

        if (accessToken) {
            response = await sendRequest(
                path,
                options,
                accessToken,
            )
        }
    }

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

export interface UploadOptions {
    /** Called as the request body is sent; `total` is the body's size in bytes. */
    onProgress?: (loaded: number, total: number) => void
    signal?: AbortSignal
    /** POST unless set; the avatar upload is a PUT (014). */
    method?: 'POST' | 'PUT'
}

interface UploadResponse {
    status: number
    text: string
}

// fetch() can't report upload progress, so uploads use XMLHttpRequest (012 research R13).
function sendUpload(
    path: string,
    formData: FormData,
    options: UploadOptions,
    accessToken: string | null,
): Promise<UploadResponse> {
    return new Promise((resolve, reject) => {
        if (options.signal?.aborted) {
            reject(new DOMException('The upload was cancelled.', 'AbortError'))
            return
        }

        const xhr = new XMLHttpRequest()
        const abort = () => xhr.abort()

        xhr.open(options.method ?? 'POST', `${API_BASE_URL}${path}`)

        if (accessToken) {
            xhr.setRequestHeader('Authorization', `Bearer ${accessToken}`)
        }

        xhr.upload.onprogress = event => {
            if (event.lengthComputable) {
                options.onProgress?.(event.loaded, event.total)
            }
        }

        const done = () => options.signal?.removeEventListener('abort', abort)

        xhr.onload = () => {
            done()
            resolve({ status: xhr.status, text: xhr.responseText })
        }
        xhr.onerror = () => {
            done()
            reject(new TypeError('The upload failed because of a network error.'))
        }
        xhr.onabort = () => {
            done()
            reject(new DOMException('The upload was cancelled.', 'AbortError'))
        }

        options.signal?.addEventListener('abort', abort, { once: true })
        xhr.send(formData)
    })
}

function parseBody(text: string): unknown {
    if (!text) {
        return undefined
    }

    try {
        return JSON.parse(text)
    } catch {
        return undefined
    }
}

/**
 * A multipart upload with progress and cancel, using the same token and refresh rules as `request()`.
 * Rejects with `ApiError` for an error status, `TypeError` for a network failure and an `AbortError`
 * `DOMException` when cancelled.
 */
async function upload<T>(
    path: string,
    formData: FormData,
    options: UploadOptions = {},
): Promise<T> {
    let accessToken = tokenStorage.getAccessToken()
    let response = await sendUpload(path, formData, options, accessToken)

    if (response.status === 401 && accessToken) {
        accessToken = await refreshAccessToken()

        if (accessToken) {
            response = await sendUpload(path, formData, options, accessToken)
        }
    }

    const body = parseBody(response.text)

    if (response.status < 200 || response.status >= 300) {
        throw new ApiError(
            `API request failed with status ${response.status}`,
            response.status,
            body,
        )
    }

    return body as T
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

    // A body is allowed because cancelling a session sends its reason (007 contract, Sessions).
    delete: <T>(path: string, body?: unknown) =>
        request<T>(path, {
            method: 'DELETE',
            body,
        }),

    upload: <T>(path: string, formData: FormData, options?: UploadOptions) =>
        upload<T>(path, formData, options),
}
