import { describe, expect, it } from 'vitest'

import { isGoogleSignInHost } from './google-host'

// 023 research R10.
describe('isGoogleSignInHost', () => {
    it.each(['localhost', 'app.example.com', 'school.md'])('allows %s', (host) => {
        expect(isGoogleSignInHost(host)).toBe(true)
    })

    it.each(['192.168.1.20', '127.0.0.1', '[::1]', '::1', 'fe80::1', ''])('refuses %s', (host) => {
        expect(isGoogleSignInHost(host)).toBe(false)
    })
})
