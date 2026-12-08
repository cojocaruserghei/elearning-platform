import type { ReactNode } from 'react'
import { NotificationToasts } from '../../features/notifications/components/NotificationToasts'
import { NotificationsRealtimeProvider } from '../../features/notifications/realtime/NotificationsRealtimeProvider'
import { AppHeader } from './AppHeader'
import { AppSidebar } from './AppSidebar'

interface AppLayoutProps {
    children: ReactNode
}

export function AppLayout({ children }: AppLayoutProps) {
    // 022: signed-in pages only, so the notifications connection stops when the user signs out.
    return (
        <NotificationsRealtimeProvider>
            <div className="min-h-screen bg-slate-50 lg:flex">
                <AppSidebar />

                <div className="flex min-w-0 flex-1 flex-col">
                    <AppHeader />
                    <main className="flex-1 p-5 lg:p-8">{children}</main>
                </div>
            </div>

            <NotificationToasts />
        </NotificationsRealtimeProvider>
    )
}
