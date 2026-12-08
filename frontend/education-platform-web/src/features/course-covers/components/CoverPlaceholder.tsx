import { coverPlaceholder } from '../cover-placeholder'
import type { CoverSize } from '../types'

interface CoverPlaceholderProps {
    title: string
    size?: CoverSize
    /** Screen-reader text, for where the placeholder stands alone; otherwise it is decorative. */
    label?: string
}

/** The title's initials on a colour derived from the title (019 clarification 3, contracts/ui.md). */
export function CoverPlaceholder({ title, size = 'card', label }: CoverPlaceholderProps) {
    const { initials, color } = coverPlaceholder(title)

    return (
        <div
            data-testid="cover-placeholder"
            role={label ? 'img' : undefined}
            aria-label={label}
            aria-hidden={label ? undefined : true}
            className="flex aspect-video w-full items-center justify-center"
            style={{ backgroundColor: color }}
        >
            <span
                className={`font-semibold tracking-wide text-white select-none ${size === 'banner' ? 'text-5xl sm:text-6xl' : 'text-3xl'}`}
            >
                {initials}
            </span>
        </div>
    )
}
