import { useState } from 'react'

import { resolveCoverUrl } from '../api/course-covers-api'
import type { CoverSize } from '../types'
import { CoverPlaceholder } from './CoverPlaceholder'

interface CourseCoverProps {
    url: string | null | undefined
    title: string
    size?: CoverSize
    className?: string
}

/**
 * A course's cover in a 16:9 box, or its placeholder when there is none or it fails to load (contracts/ui.md
 * "CourseCover"). The picture is decorative: the title next to it names the course.
 */
export function CourseCover({ url, title, size = 'card', className = '' }: CourseCoverProps) {
    const src = resolveCoverUrl(url)
    // Keyed by the URL, so a new cover gets a fresh try after an earlier one failed.
    const [failedSrc, setFailedSrc] = useState<string | null>(null)
    const showImage = src !== null && failedSrc !== src

    return (
        <div className={`aspect-video w-full overflow-hidden bg-slate-100 ${className}`}>
            {showImage
                ? (
                    <img
                        src={src}
                        alt=""
                        loading={size === 'banner' ? 'eager' : 'lazy'}
                        decoding="async"
                        onError={() => setFailedSrc(src)}
                        className="h-full w-full object-cover"
                    />
                )
                : <CoverPlaceholder title={title} size={size} />}
        </div>
    )
}
