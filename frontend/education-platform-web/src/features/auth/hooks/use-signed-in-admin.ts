import { tokenStorage } from '../token-storage'
import { useCurrentUser } from './use-current-user'

/**
 * Whether a signed-in Admin is looking at a public page (016 FR-007, FR-008). Makes no request when
 * nobody is signed in.
 */
export function useSignedInAdmin(): boolean {
    const signedIn = Boolean(tokenStorage.getAccessToken())
    const { data: currentUser } = useCurrentUser({ enabled: signedIn })

    return signedIn && Boolean(currentUser?.roles.includes('Admin'))
}
