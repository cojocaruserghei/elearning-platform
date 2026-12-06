
import { Navigate, Route, Routes } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { ProtectedRoute } from './features/auth/components/ProtectedRoute'
import { CoursePage } from './pages/CoursePage'
import { CreateCoursePage } from './pages/CreateCoursePage'
import { AppLayout } from './components/layout/AppLayout'
import { DashboardPage } from './pages/DashboardPage'
import { CoursesPage } from './pages/CoursesPage'
import { LoginPage } from './pages/LoginPage'
import { RegisterPage } from './pages/RegisterPage'
import { CatalogPage } from './pages/CatalogPage'
import { CatalogCoursePage } from './pages/CatalogCoursePage'
import { CatalogLayoutSwitch } from './components/layout/CatalogLayoutSwitch'
import { NotificationsPage } from './pages/NotificationsPage'
import { SettingsPage } from './pages/SettingsPage'
import { UnsubscribePage } from './pages/UnsubscribePage'
import { MyInvitationsPage } from './pages/MyInvitationsPage'

import { RoleProtectedRoute } from './features/auth/components/RoleProtectedRoute'
import { SchedulePage } from './pages/SchedulePage'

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
        <Routes>
            <Route path="/login" element={<LoginPage />} />
            <Route path="/register" element={<RegisterPage />} />

            {/* 011: unsubscribe links work without signing in. */}
            <Route path="/unsubscribe" element={<UnsubscribePage />} />

            {/* 006: the catalog is public, outside ProtectedRoute. */}
            <Route
                path="/catalog"
                element={<CatalogLayoutSwitch><CatalogPage /></CatalogLayoutSwitch>}
            />
            <Route
                path="/catalog/:id"
                element={<CatalogLayoutSwitch><CatalogCoursePage /></CatalogLayoutSwitch>}
            />

            <Route
                path="/*"
                element={
                    <ProtectedRoute>
                        <AppLayout>
                            <Routes>
                                <Route path="/" element={<DashboardPage />} />
                                <Route path="/courses" element={<CoursesPage />} />
                                {/* 007: before /courses/:id, so "new" isn't read as an ID. */}
                                <Route
                                    path="/courses/new"
                                    element={
                                        <RoleProtectedRoute allowedRoles={['Admin', 'Teacher']}>
                                            <CreateCoursePage />
                                        </RoleProtectedRoute>
                                    }
                                />
                                <Route
                                    path="/courses/:id"
                                    element={<CoursePage />}
                                />
                                <Route
                                    path="/live-classes"
                                    element={<PlaceholderPage title={t('navigation.liveClasses')} />}
                                />
                                <Route
                                    path="/schedule"
                                    element={<SchedulePage />}
                                />
                                <Route
                                    path="/students"
                                    element={
                                        <RoleProtectedRoute allowedRoles={['Admin', 'Teacher']}>
                                            <PlaceholderPage title={t('navigation.students')} />
                                        </RoleProtectedRoute>
                                    }
                                />
                                <Route path="/settings" element={<SettingsPage />} />
                                <Route path="/notifications" element={<NotificationsPage />} />
                                {/* 008 US3: a student's invitations. */}
                                <Route
                                    path="/invitations"
                                    element={
                                        <RoleProtectedRoute allowedRoles={['Student']}>
                                            <MyInvitationsPage />
                                        </RoleProtectedRoute>
                                    }
                                />
                                <Route path="*" element={<Navigate to="/" replace />} />
                            </Routes>
                        </AppLayout>
                    </ProtectedRoute>
                }
            />
        </Routes>
    )
}


function App() {
    return <AppRoutes />
}

export default App
