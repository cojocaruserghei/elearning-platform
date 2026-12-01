import type { ReactNode } from 'react'
import { AppHeader } from './AppHeader'
import { AppSidebar } from './AppSidebar'

interface AppLayoutProps {
    children: ReactNode
}

export function AppLayout({ children }: AppLayoutProps) {
    return (
        <div className="min-h-screen bg-slate-50 lg:flex">
            <AppSidebar />

            <div className="flex min-w-0 flex-1 flex-col">
                <AppHeader />
                <main className="flex-1 p-5 lg:p-8">{children}</main>
            </div>
        </div>
    )
}
