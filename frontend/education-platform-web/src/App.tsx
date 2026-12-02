
import { Navigate, Route, Routes } from 'react-router-dom'
import { useTranslation } from 'react-i18next'

import { AppLayout } from './components/layout/AppLayout'
import { DashboardPage } from './pages/DashboardPage'

function PlaceholderPage({ title }: { title: string }) {
    return (
        <div className="mx-auto max-w-7xl">
            <h2 className="text-2xl font-semibold text-slate-900">{title}</h2>
            <p className="mt-2 text-sm text-slate-500">
                This page is under development.
            </p>
        </div>
    )
}

function AppRoutes() {
    const { t } = useTranslation()

    return (
        <AppLayout>
            <Routes>
                <Route path="/" element={<DashboardPage />} />
                <Route
                    path="/courses"
                    element={<PlaceholderPage title={t('navigation.courses')} />}
                />
                <Route
                    path="/live-classes"
                    element={<PlaceholderPage title={t('navigation.liveClasses')} />}
                />
                <Route
                    path="/schedule"
                    element={<PlaceholderPage title={t('navigation.schedule')} />}
                />
                <Route
                    path="/students"
                    element={<PlaceholderPage title={t('navigation.students')} />}
                />
                <Route
                    path="/settings"
                    element={<PlaceholderPage title={t('navigation.settings')} />}
                />

                <Route path="*" element={<Navigate to="/" replace />} />
            </Routes>
        </AppLayout>
    )
}

function App() {
    return <AppRoutes />
}

export default App
