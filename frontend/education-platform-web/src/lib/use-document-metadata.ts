import { useEffect } from 'react'

/**
 * Sets the tab title and the `description` meta tag while the calling page is shown, and puts the previous
 * values back when it goes (024 FR-010). It updates the tags `index.html` already has rather than adding new
 * ones, because a second `<title>` would not change the tab and a second description would be ambiguous.
 */
export function useDocumentMetadata(title: string, description: string) {
    useEffect(() => {
        const previousTitle = document.title
        const existing = document.head.querySelector<HTMLMetaElement>('meta[name="description"]')
        const created = !existing
        const meta = existing ?? document.createElement('meta')

        if (created) {
            meta.name = 'description'
            document.head.appendChild(meta)
        }

        const previousDescription = meta.content

        document.title = title
        meta.content = description

        return () => {
            document.title = previousTitle

            if (created) {
                meta.remove()
            } else {
                meta.content = previousDescription
            }
        }
    }, [title, description])
}
