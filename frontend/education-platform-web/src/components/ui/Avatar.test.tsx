import { fireEvent, render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'

import { Avatar } from './Avatar'
import { initialsOf } from './avatar-initials'

describe('initialsOf', () => {
    it('takes the first letters of the first two words', () => {
        expect(initialsOf('ana maria popescu')).toBe('AM')
        expect(initialsOf('  Ion ')).toBe('I')
        expect(initialsOf('')).toBe('?')
    })
})

describe('Avatar', () => {
    it('shows the image when there is a URL', () => {
        render(<Avatar name="Ana Pop" avatarUrl="https://storage.test/a.webp" />)

        expect(screen.getByRole('img', { name: 'Ana Pop' }).tagName).toBe('IMG')
    })

    it('shows initials without a URL', () => {
        render(<Avatar name="Ana Pop" />)

        expect(screen.getByRole('img', { name: 'Ana Pop' })).toHaveTextContent('AP')
    })

    it('falls back to initials when the image fails to load', () => {
        render(<Avatar name="Ana Pop" avatarUrl="https://storage.test/expired.webp" />)

        fireEvent.error(screen.getByRole('img', { name: 'Ana Pop' }))

        expect(screen.getByRole('img', { name: 'Ana Pop' })).toHaveTextContent('AP')
    })
})
