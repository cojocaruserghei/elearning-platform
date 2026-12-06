import { useTranslation } from 'react-i18next'

import { useCurrentUser } from '../features/auth/hooks/use-current-user'
import { LiveClassesPage } from './LiveClassesPage'
import { PlaceholderPage } from './PlaceholderPage'

/** 016 FR-016: Admins get the Live classes page; everyone else keeps the placeholder. */
export function LiveClassesRoute() {
    const { t } = useTranslation()
    const { data: currentUser, isLoading } = useCurrentUser()

    if (isLoading) {
        return null
    }

    return currentUser?.roles.includes('Admin')
        ? <LiveClassesPage />
        : <PlaceholderPage title={t('navigation.liveClasses')} />
}
