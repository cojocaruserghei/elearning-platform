import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import { tokenStorage } from '../features/auth/token-storage'
import { ApiError, apiClient } from './api-client'

// 012 research R13: uploads go through XMLHttpRequest for progress and cancel.

class FakeXhr {
    static instances: FakeXhr[] = []

    method = ''
    url = ''
    headers: Record<string, string> = {}
    body: unknown = null
    status = 0
    responseText = ''
    upload: { onprogress: ((event: { lengthComputable: boolean, loaded: number, total: number }) => void) | null } = { onprogress: null }
    onload: (() => void) | null = null
    onerror: (() => void) | null = null
    onabort: (() => void) | null = null

    constructor() {
        FakeXhr.instances.push(this)
    }

    open(method: string, url: string) {
        this.method = method
        this.url = url
    }

    setRequestHeader(name: string, value: string) {
        this.headers[name] = value
    }

    send(body: unknown) {
        this.body = body
    }

    abort() {
        this.onabort?.()
    }

    respond(status: number, body?: unknown) {
        this.status = status
        this.responseText = body === undefined ? '' : JSON.stringify(body)
        this.onload?.()
    }
}

const flush = () => new Promise(resolve => setTimeout(resolve, 0))

describe('apiClient.upload', () => {
    beforeEach(() => {
        FakeXhr.instances = []
        vi.stubGlobal('XMLHttpRequest', FakeXhr)
        tokenStorage.save({ accessToken: 'access-1' } as never)
    })

    afterEach(() => {
        vi.unstubAllGlobals()
        tokenStorage.clear()
    })

    it('posts the form with the bearer token and reports progress', async () => {
        const form = new FormData()
        const progress: number[] = []
        const pending = apiClient.upload<{ id: string }>('/api/courses/c1/materials', form, {
            onProgress: (loaded, total) => progress.push(loaded / total),
        })

        const xhr = FakeXhr.instances[0]!
        expect(xhr.method).toBe('POST')
        expect(xhr.url).toMatch(/\/api\/courses\/c1\/materials$/)
        expect(xhr.headers.Authorization).toBe('Bearer access-1')
        expect(xhr.body).toBe(form)

        xhr.upload.onprogress?.({ lengthComputable: true, loaded: 50, total: 100 })
        xhr.respond(201, { id: 'm1' })

        await expect(pending).resolves.toEqual({ id: 'm1' })
        expect(progress).toEqual([0.5])
    })

    it('rejects with ApiError and the problem body for an error status', async () => {
        const pending = apiClient.upload('/api/x', new FormData())
        FakeXhr.instances[0]!.respond(409, { error: 'QuotaExceeded', remainingBytes: 10 })

        const error = await pending.catch((caught: unknown) => caught) as ApiError
        expect(error).toBeInstanceOf(ApiError)
        expect(error.status).toBe(409)
        expect(error.responseBody).toEqual({ error: 'QuotaExceeded', remainingBytes: 10 })
    })

    it('refreshes the token once after a 401 and sends again', async () => {
        const fetchMock = vi.fn().mockResolvedValue(new Response(
            JSON.stringify({ accessToken: 'access-2' }),
            { status: 200 },
        ))
        vi.stubGlobal('fetch', fetchMock)

        const pending = apiClient.upload('/api/x', new FormData())
        FakeXhr.instances[0]!.respond(401)
        await flush()
        await flush()

        const retry = FakeXhr.instances[1]!
        expect(retry.headers.Authorization).toBe('Bearer access-2')
        retry.respond(201, { ok: true })

        await expect(pending).resolves.toEqual({ ok: true })
        expect(fetchMock).toHaveBeenCalledTimes(1)
        const [url, init] = fetchMock.mock.calls[0]! as [string, RequestInit]
        expect(url).toMatch(/\/api\/identity\/refresh$/)
        expect(init.credentials).toBe('include')
        expect(init.body).toBeUndefined()
    })

    it('rejects with an AbortError when cancelled', async () => {
        const controller = new AbortController()
        const pending = apiClient.upload('/api/x', new FormData(), { signal: controller.signal })

        controller.abort()

        await expect(pending).rejects.toMatchObject({ name: 'AbortError' })
    })

    it('rejects with a TypeError on a network failure', async () => {
        const pending = apiClient.upload('/api/x', new FormData())
        FakeXhr.instances[0]!.onerror?.()

        await expect(pending).rejects.toBeInstanceOf(TypeError)
    })
})

// The refresh token is an HttpOnly cookie (005 FR-006b): refresh sends no body and relies on credentials.
describe('apiClient.get refresh', () => {
    const json = (status: number, body?: unknown) =>
        new Response(body === undefined ? null : JSON.stringify(body), { status })

    beforeEach(() => {
        tokenStorage.save({ accessToken: 'access-1' } as never)
    })

    afterEach(() => {
        vi.unstubAllGlobals()
        tokenStorage.clear()
    })

    it('refreshes through the cookie after a 401 and retries with the new token', async () => {
        const fetchMock = vi.fn()
            .mockResolvedValueOnce(json(401))
            .mockResolvedValueOnce(json(200, { accessToken: 'access-2' }))
            .mockResolvedValueOnce(json(200, { ok: true }))
        vi.stubGlobal('fetch', fetchMock)

        await expect(apiClient.get('/api/x')).resolves.toEqual({ ok: true })

        const [, refreshInit] = fetchMock.mock.calls[1]! as [string, RequestInit]
        expect(refreshInit.credentials).toBe('include')
        expect(refreshInit.body).toBeUndefined()
        const [, retryInit] = fetchMock.mock.calls[2]! as [string, RequestInit]
        expect(new Headers(retryInit.headers).get('Authorization')).toBe('Bearer access-2')
        expect(tokenStorage.getAccessToken()).toBe('access-2')
    })

    it('signs out locally when the refresh is refused', async () => {
        const fetchMock = vi.fn()
            .mockResolvedValueOnce(json(401))
            .mockResolvedValueOnce(json(401))
        vi.stubGlobal('fetch', fetchMock)

        await expect(apiClient.get('/api/x')).rejects.toBeInstanceOf(ApiError)

        expect(fetchMock).toHaveBeenCalledTimes(2)
        expect(tokenStorage.getAccessToken()).toBeNull()
    })

    it('does not refresh without an access token or for identity endpoints', async () => {
        const fetchMock = vi.fn().mockImplementation(() => Promise.resolve(json(401)))
        vi.stubGlobal('fetch', fetchMock)

        await expect(apiClient.post('/api/identity/login', {})).rejects.toBeInstanceOf(ApiError)
        tokenStorage.clear()
        await expect(apiClient.get('/api/x')).rejects.toBeInstanceOf(ApiError)

        expect(fetchMock).toHaveBeenCalledTimes(2)
    })
})
