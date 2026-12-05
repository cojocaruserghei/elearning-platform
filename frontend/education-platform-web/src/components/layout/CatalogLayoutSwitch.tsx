import type { ReactNode } from 'react'

import { tokenStorage } from '../../features/auth/token-storage'
import { AppLayout } from './AppLayout'
import { GuestLayout } from './GuestLayout'

interface CatalogLayoutSwitchProps {
    children: ReactNode
}

/** The catalog is public: guests get the guest layout, signed-in users the normal app layout (006). */
export function CatalogLayoutSwitch({ children }: CatalogLayoutSwitchProps) {
    return tokenStorage.getAccessToken()
        ? <AppLayout>{children}</AppLayout>
        : <GuestLayout>{children}</GuestLayout>
}
