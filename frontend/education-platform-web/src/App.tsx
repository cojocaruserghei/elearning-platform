
import { lazy, Suspense } from 'react'
import { Navigate, Route, Routes } from 'react-router-dom'
import { ProtectedRoute } from './features/auth/components/ProtectedRoute'
import { AdminDashboardPage } from './pages/AdminDashboardPage'
import { CoursePage } from './pages/CoursePage'
import { CreateCoursePage } from './pages/CreateCoursePage'
import { AppLayout } from './components/layout/AppLayout'
import { CoursesPage } from './pages/CoursesPage'
import { LoginPage } from './pages/LoginPage'
import { GoogleSignInCompletePage } from './pages/GoogleSignInCompletePage'
import { RegisterPage } from './pages/RegisterPage'
import { CatalogPage } from './pages/CatalogPage'
import { CatalogCoursePage } from './pages/CatalogCoursePage'
import { CatalogLayoutSwitch } from './components/layout/CatalogLayoutSwitch'
import { HomeRoute } from './components/layout/HomeRoute'
import { NotificationsPage } from './pages/NotificationsPage'
import { SettingsPage } from './pages/SettingsPage'
import { UnsubscribePage } from './pages/UnsubscribePage'
import { MyInvitationsPage } from './pages/MyInvitationsPage'

import { RoleProtectedRoute } from './features/auth/components/RoleProtectedRoute'
import { SchedulePage } from './pages/SchedulePage'
import { UsersPage } from './pages/UsersPage'
import { UserProfilePage } from './pages/UserProfilePage'
import { LiveClassesRoute } from './pages/LiveClassesRoute'
import { StudentsPage } from './pages/StudentsPage'

// 013: hls.js loads only with the player page.
const RecordingPage = lazy(() => import('./pages/RecordingPage'))

// 016 US3: livekit-client loads only with the view-only screen.
const WatchClassroomPage = lazy(() => import('./pages/WatchClassroomPage'))

// 017: the classroom (livekit-client, SignalR) and its read-only chat load on demand.
const ClassroomPage = lazy(() => import('./pages/ClassroomPage'))
const SessionChatPage = lazy(() => import('./pages/SessionChatPage'))


function AppRoutes() {
    return (
        <Routes>
            <Route path="/login" element={<LoginPage />} />
            <Route path="/register" element={<RegisterPage />} />

            {/* 023: finishes Google sign-in; public, because the user is not signed in yet. */}
            <Route path="/auth/google/complete" element={<GoogleSignInCompletePage />} />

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

            {/* 024: the landing page for visitors, the dashboard for signed-in users. */}
            <Route path="/" element={<HomeRoute />} />

            <Route
                path="/*"
                element={
                    <ProtectedRoute>
                        <AppLayout>
                            <Routes>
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
                                    element={<LiveClassesRoute />}
                                />
                                <Route
                                    path="/live-classes/:classroomId/watch"
                                    element={
                                        <RoleProtectedRoute allowedRoles={['Admin']}>
                                            <Suspense fallback={null}>
                                                <WatchClassroomPage />
                                            </Suspense>
                                        </RoleProtectedRoute>
                                    }
                                />
                                <Route
                                    path="/classrooms/:classroomId"
                                    element={
                                        <Suspense fallback={null}>
                                            <ClassroomPage />
                                        </Suspense>
                                    }
                                />
                                <Route
                                    path="/classrooms/:classroomId/chat"
                                    element={
                                        <Suspense fallback={null}>
                                            <SessionChatPage />
                                        </Suspense>
                                    }
                                />
                                <Route
                                    path="/schedule"
                                    element={<SchedulePage />}
                                />
                                <Route
                                    path="/students"
                                    element={
                                        <RoleProtectedRoute allowedRoles={['Admin', 'Teacher']} deniedRoles={['Admin']}>
                                            <StudentsPage />
                                        </RoleProtectedRoute>
                                    }
                                />
                                <Route
                                    path="/recordings/:recordingId"
                                    element={(
                                        <Suspense fallback={<div className="mx-auto h-96 max-w-6xl animate-pulse rounded-xl bg-slate-100" />}>
                                            <RecordingPage />
                                        </Suspense>
                                    )}
                                />
                                {/* 014 US2, US3: the Admin's user list and a user's profile. */}
                                <Route
                                    path="/users"
                                    element={
                                        <RoleProtectedRoute allowedRoles={['Admin']}>
                                            <UsersPage />
                                        </RoleProtectedRoute>
                                    }
                                />
                                <Route
                                    path="/users/:id"
                                    element={
                                        <RoleProtectedRoute allowedRoles={['Admin', 'Teacher']}>
                                            <UserProfilePage />
                                        </RoleProtectedRoute>
                                    }
                                />
                                {/* 028: what Admins see on "/", at an address of its own. */}
                                <Route
                                    path="/admin/dashboard"
                                    element={
                                        <RoleProtectedRoute allowedRoles={['Admin']}>
                                            <AdminDashboardPage />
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
