
import { useMemo, useState } from 'react'
import {
    BookOpen,
    Clock,
    GraduationCap,
    Plus,
    Search,
    Users,
} from 'lucide-react'
import { useTranslation } from 'react-i18next'

import { PageContainer } from '../components/ui/PageContainer'
import { PageHeader } from '../components/ui/PageHeader'

type CourseStatus = 'published' | 'draft' | 'archived'

interface Course {
    id: string
    title: string
    description: string
    instructor: string
    category: string
    students: number
    lessons: number
    updatedAt: string
    status: CourseStatus
}

const sampleCourses: Course[] = [
    {
        id: '1',
        title: 'Introduction to C#',
        description: 'Learn the fundamentals of C# and object-oriented programming.',
        instructor: 'John Smith',
        category: 'Programming',
        students: 124,
        lessons: 18,
        updatedAt: '2026-11-28',
        status: 'published',
    },
    {
        id: '2',
        title: 'ASP.NET Core Web API',
        description: 'Build modern REST APIs using ASP.NET Core and Entity Framework.',
        instructor: 'Sarah Johnson',
        category: 'Programming',
        students: 86,
        lessons: 24,
        updatedAt: '2026-11-25',
        status: 'published',
    },
    {
        id: '3',
        title: 'Database Design Fundamentals',
        description: 'Understand relational databases, normalization and SQL.',
        instructor: 'Michael Brown',
        category: 'Databases',
        students: 0,
        lessons: 12,
        updatedAt: '2026-11-20',
        status: 'draft',
    },
    {
        id: '4',
        title: 'Frontend Development with React',
        description: 'Learn component-based frontend development with React.',
        instructor: 'Emily Davis',
        category: 'Frontend',
        students: 45,
        lessons: 20,
        updatedAt: '2026-10-15',
        status: 'published',
    },
    {
        id: '5',
        title: 'Legacy Programming Course',
        description: 'An archived example course.',
        instructor: 'John Smith',
        category: 'Programming',
        students: 32,
        lessons: 10,
        updatedAt: '2026-08-10',
        status: 'archived',
    },
]

type CourseFilter = 'all' | CourseStatus

export function CoursesPage() {
    const { t } = useTranslation()

    const [search, setSearch] = useState('')
    const [filter, setFilter] = useState<CourseFilter>('all')

    const filteredCourses = useMemo(() => {
        const normalizedSearch = search.trim().toLowerCase()

        return sampleCourses.filter((course) => {
            const matchesFilter =
                filter === 'all' || course.status === filter

            const matchesSearch =
                normalizedSearch.length === 0 ||
                course.title.toLowerCase().includes(normalizedSearch) ||
                course.description.toLowerCase().includes(normalizedSearch) ||
                course.instructor.toLowerCase().includes(normalizedSearch)

            return matchesFilter && matchesSearch
        })
    }, [search, filter])

    const filters: { id: CourseFilter; label: string }[] = [
        { id: 'all', label: t('courses.allCourses') },
        { id: 'published', label: t('courses.published') },
        { id: 'draft', label: t('courses.draft') },
        { id: 'archived', label: t('courses.archived') },
    ]

    return (
        <PageContainer>
            <PageHeader
                title={t('navigation.courses')}
                description={t('pages.courses.subtitle')}
                actions={
                    <button
                        type="button"
                        disabled
                        title="Course creation will be implemented later"
                        className="inline-flex cursor-not-allowed items-center gap-2 rounded-lg bg-indigo-600 px-4 py-2.5 text-sm font-medium text-white opacity-60"
                    >
                        <Plus size={17} />
                        {t('courses.createCourse')}
                    </button>
                }
            />

            <section className="space-y-5">
                <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
                    <div className="flex flex-wrap gap-2">
                        {filters.map(({ id, label }) => (
                            <button
                                key={id}
                                type="button"
                                onClick={() => setFilter(id)}
                                className={[
                                    'rounded-lg px-3 py-2 text-sm font-medium transition-colors',
                                    filter === id
                                        ? 'bg-indigo-50 text-indigo-700'
                                        : 'text-slate-600 hover:bg-slate-100',
                                ].join(' ')}
                            >
                                {label}
                            </button>
                        ))}
                    </div>

                    <div className="flex items-center gap-2 rounded-lg border border-slate-200 bg-white px-3 py-2">
                        <Search size={17} className="text-slate-400" />

                        <input
                            type="search"
                            value={search}
                            onChange={(event) => setSearch(event.target.value)}
                            placeholder={t('courses.searchPlaceholder')}
                            className="w-full bg-transparent text-sm outline-none placeholder:text-slate-400 sm:w-56"
                        />
                    </div>
                </div>

                {filteredCourses.length === 0 ? (
                    <div className="rounded-xl border border-dashed border-slate-300 bg-white p-12 text-center">
                        <BookOpen size={32} className="mx-auto text-slate-400" />

                        <h3 className="mt-4 font-semibold text-slate-800">
                            {t('courses.noCourses')}
                        </h3>

                        <p className="mt-1 text-sm text-slate-500">
                            {t('courses.emptyDescription')}
                        </p>
                    </div>
                ) : (
                    <div className="grid gap-5 md:grid-cols-2 xl:grid-cols-3">
                        {filteredCourses.map((course) => (
                            <article
                                key={course.id}
                                className="overflow-hidden rounded-xl border border-slate-200 bg-white transition-shadow hover:shadow-md"
                            >
                                <div className="flex h-36 items-center justify-center bg-gradient-to-br from-indigo-500 to-violet-600">
                                    <GraduationCap size={52} className="text-white/90" />
                                </div>

                                <div className="space-y-4 p-5">
                                    <div className="flex items-center justify-between gap-3">
                    <span className="rounded-full bg-slate-100 px-2.5 py-1 text-xs font-medium text-slate-600">
                      {course.category}
                    </span>

                                        <span
                                            className={[
                                                'rounded-full px-2.5 py-1 text-xs font-medium',
                                                course.status === 'published'
                                                    ? 'bg-emerald-50 text-emerald-700'
                                                    : course.status === 'draft'
                                                        ? 'bg-amber-50 text-amber-700'
                                                        : 'bg-slate-100 text-slate-600',
                                            ].join(' ')}
                                        >
                      {t(`courses.${course.status}`)}
                    </span>
                                    </div>

                                    <div>
                                        <h3 className="font-semibold text-slate-900">
                                            {course.title}
                                        </h3>

                                        <p className="mt-1 line-clamp-2 min-h-10 text-sm text-slate-500">
                                            {course.description}
                                        </p>

                                        <p className="mt-3 text-xs text-slate-500">
                                            {course.instructor}
                                        </p>
                                    </div>

                                    <div className="flex items-center gap-4 border-t border-slate-100 pt-4 text-xs text-slate-500">
                    <span className="flex items-center gap-1.5">
                      <Users size={15} />
                        {course.students} {t('courses.students')}
                    </span>

                                        <span className="flex items-center gap-1.5">
                      <BookOpen size={15} />
                                            {course.lessons} {t('courses.lessons')}
                    </span>
                                    </div>

                                    <div className="flex items-center justify-between">
                    <span className="flex items-center gap-1.5 text-xs text-slate-400">
                      <Clock size={14} />
                        {t('courses.updated')} {course.updatedAt}
                    </span>

                                        <button
                                            type="button"
                                            disabled
                                            className="text-sm font-medium text-indigo-600 opacity-60"
                                        >
                                            {t('courses.viewCourse')}
                                        </button>
                                    </div>
                                </div>
                            </article>
                        ))}
                    </div>
                )}
            </section>
        </PageContainer>
    )
}
