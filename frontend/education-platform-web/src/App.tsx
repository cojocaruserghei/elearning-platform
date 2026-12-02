import {
    ArrowUpRight,
    BookOpen,
    CalendarDays,
    Clock,
    Video,
} from 'lucide-react'
import { AppLayout } from './components/layout/AppLayout'
import { useTranslation } from 'react-i18next'

const stats = [
    {
        label: 'Enrolled Courses',
        value: '8',
        description: 'Courses you are enrolled in',
        icon: BookOpen,
    },
    {
        label: 'Upcoming Classes',
        value: '3',
        description: 'Scheduled live sessions',
        icon: Video,
    },
    {
        label: 'Learning Hours',
        value: '24.5',
        description: 'Hours spent learning',
        icon: Clock,
    },
    {
        label: 'Completed Courses',
        value: '2',
        description: 'Successfully completed',
        icon: CalendarDays,
    },
]

function App() {
    const { t } = useTranslation()
    return (
        <AppLayout>
            <div className="mx-auto max-w-7xl space-y-8">
                <section>
                    <h2 className="text-2xl font-bold tracking-tight text-slate-900">
                        Good morning!
                    </h2>
                    <p className="mt-1 text-sm text-slate-500">
                        Here is what's happening with your learning today.
                    </p>
                </section>

                <section className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
                    {stats.map(({ label, value, description, icon: Icon }) => (
                        <div
                            key={label}
                            className="rounded-xl border border-slate-200 bg-white p-5"
                        >
                            <div className="flex items-center justify-between">
                <span className="text-sm font-medium text-slate-500">
                  {label}
                </span>
                                <div className="rounded-lg bg-indigo-50 p-2 text-indigo-600">
                                    <Icon size={19} />
                                </div>
                            </div>

                            <p className="mt-4 text-3xl font-bold text-slate-900">{value}</p>
                            <p className="mt-1 text-xs text-slate-500">{description}</p>
                        </div>
                    ))}
                </section>

                <section className="grid gap-6 xl:grid-cols-3">
                    <div className="rounded-xl border border-slate-200 bg-white p-6 xl:col-span-2">
                        <div className="flex items-center justify-between">
                            <div>
                                <h3 className="font-semibold text-slate-900">
                                    Upcoming live classes
                                </h3>
                                <p className="mt-1 text-sm text-slate-500">
                                    Your next scheduled learning sessions
                                </p>
                            </div>

                            <a
                                href="#"
                                className="flex items-center gap-1 text-sm font-medium text-indigo-600 hover:text-indigo-700"
                            >
                                View schedule <ArrowUpRight size={16} />
                            </a>
                        </div>

                        <div className="mt-8 rounded-lg border border-dashed border-slate-300 p-8 text-center">
                            <CalendarDays
                                size={28}
                                className="mx-auto text-slate-400"
                            />
                            <p className="mt-3 text-sm font-medium text-slate-700">
                                No upcoming classes yet
                            </p>
                            <p className="mt-1 text-xs text-slate-500">
                                Your scheduled live sessions will appear here.
                            </p>
                        </div>
                    </div>

                    <div className="rounded-xl border border-slate-200 bg-white p-6">
                        <h3 className="font-semibold text-slate-900">Continue learning</h3>
                        <p className="mt-1 text-sm text-slate-500">
                            Pick up where you left off
                        </p>

                        <div className="mt-8 rounded-lg bg-slate-50 p-5 text-center">
                            <BookOpen size={28} className="mx-auto text-slate-400" />
                            <p className="mt-3 text-sm font-medium text-slate-700">
                                No courses to display
                            </p>
                            <p className="mt-1 text-xs text-slate-500">
                                Your enrolled courses will appear here.
                            </p>
                        </div>
                    </div>
                </section>
            </div>
        </AppLayout>
    )
}

export default App
