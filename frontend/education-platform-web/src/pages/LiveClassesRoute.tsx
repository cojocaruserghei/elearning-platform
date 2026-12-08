import { useCurrentUser } from '../features/auth/hooks/use-current-user'
import { LiveClassesPage } from './LiveClassesPage'
import { LiveNowPage } from './LiveNowPage'

/** 016 FR-016: Admins get the Live classes page; 018: everyone else gets Live Now. */
export function LiveClassesRoute() {
    const { data: currentUser, isLoading } = useCurrentUser()

    if (isLoading) {
        return null
    }

    return currentUser?.roles.includes('Admin')
        ? <LiveClassesPage />
        : <LiveNowPage />
}
