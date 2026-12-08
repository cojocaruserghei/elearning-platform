import { useTranslation } from 'react-i18next'

import { LandingCourses } from '../features/landing/components/LandingCourses'
import { LandingHero } from '../features/landing/components/LandingHero'
import { LandingSteps } from '../features/landing/components/LandingSteps'
import { useDocumentMetadata } from '../lib/use-document-metadata'

/**
 * The public landing page for visitors at the main address (024). The layout supplies the header and the footer;
 * each section sets its own width and padding because the layout runs full width.
 */
export function LandingPage() {
    const { t } = useTranslation()

    // Follows the language picker; restored when the visitor signs in and leaves the page (FR-010).
    useDocumentMetadata(t('landing.meta.title'), t('landing.meta.description'))

    return (
        <>
            <LandingHero />
            <LandingCourses />
            <LandingSteps />
        </>
    )
}
