// 028 contracts/admin-dashboard-api.md.

export type DashboardCourseStatus = 'Draft' | 'Published' | 'Archived'

export interface DashboardSummary {
    courses: {
        draft: number
        published: number
        archived: number
        total: number
    }
    students: {
        enrolled: number
        notEnrolled: number
        total: number
    }
    recordings: {
        count: number
        totalSeconds: number
    }
    documents: {
        count: number
        totalBytes: number
    }
    generatedAt: string
}

export interface CourseSizeGroup {
    key: 'none' | 'small' | 'medium' | 'large'
    minStudents: number
    /** Null for the last group, which has no upper bound. */
    maxStudents: number | null
    courseCount: number
}

export interface TopCourse {
    rank: number
    courseId: string
    title: string
    status: DashboardCourseStatus
    teacherDisplayName: string
    enrolledStudents: number
}

export interface CourseEnrollmentStats {
    sizeGroups: CourseSizeGroup[]
    topCourses: TopCourse[]
    generatedAt: string
}

export const trendRanges = ['Last30Days', 'Last12Weeks', 'Last12Months'] as const

export type TrendRange = (typeof trendRanges)[number]

export interface TrendPeriod {
    /** The period's first day in the Admin's time zone, as `yyyy-MM-dd`. */
    periodStart: string
    enrollments: number
    registrations: number
}

export interface EnrollmentTrend {
    range: TrendRange
    timeZone: string
    periods: TrendPeriod[]
    totals: {
        enrollments: number
        registrations: number
    }
    generatedAt: string
}
