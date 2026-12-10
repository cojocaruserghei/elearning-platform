import { useTranslation } from 'react-i18next'

/** 027 FR-017: marks a course whose teacher's account is deactivated. Shown to Admins only. */
export function InactiveTeacherBadge() {
    const { t } = useTranslation()

    return (
        <span className="rounded-full bg-amber-100 px-2 py-0.5 text-xs font-medium text-amber-800">
            {t('courses.teacher.inactive')}
        </span>
    )
}
