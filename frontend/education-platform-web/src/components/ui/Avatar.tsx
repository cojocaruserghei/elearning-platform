import { useState } from 'react'

import { initialsOf } from './avatar-initials'

const sizes = {
    sm: 'h-8 w-8 text-xs',
    md: 'h-10 w-10 text-sm',
    lg: 'h-20 w-20 text-2xl',
} as const

const colors = [
    'bg-sky-100 text-sky-800',
    'bg-emerald-100 text-emerald-800',
    'bg-amber-100 text-amber-800',
    'bg-rose-100 text-rose-800',
    'bg-violet-100 text-violet-800',
    'bg-teal-100 text-teal-800',
]

function colorOf(name: string): string {
    let hash = 0
    for (const character of name) {
        hash = (hash * 31 + character.charCodeAt(0)) >>> 0
    }

    return colors[hash % colors.length]
}

interface AvatarProps {
    name: string
    avatarUrl?: string | null
    size?: keyof typeof sizes
    /** True when the name is shown next to the avatar, so screen readers don't read it twice. */
    decorative?: boolean
}

/**
 * A user's avatar (014 contracts/profiles-ui.md "Shared"): the signed image when there is one and it
 * loads, otherwise the initials. An expired link falls back to the initials too.
 */
export function Avatar({ name, avatarUrl, size = 'md', decorative = false }: AvatarProps) {
    const [failedUrl, setFailedUrl] = useState<string | null>(null)
    const showImage = Boolean(avatarUrl) && failedUrl !== avatarUrl
    const base = `inline-flex shrink-0 items-center justify-center overflow-hidden rounded-full ${sizes[size]}`

    if (showImage) {
        return (
            <img
                src={avatarUrl!}
                alt={decorative ? '' : name}
                className={`${base} object-cover`}
                onError={() => setFailedUrl(avatarUrl ?? null)}
            />
        )
    }

    return (
        <span
            role={decorative ? undefined : 'img'}
            aria-label={decorative ? undefined : name}
            aria-hidden={decorative ? true : undefined}
            className={`${base} font-semibold ${colorOf(name)}`}
        >
            {initialsOf(name)}
        </span>
    )
}
