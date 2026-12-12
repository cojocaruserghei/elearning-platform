import type { LucideIcon } from 'lucide-react'

interface StatCardProps {
    label: string
    value: string
    detail: string
    icon: LucideIcon
}

export function StatCard({ label, value, detail, icon: Icon }: StatCardProps) {
    return (
        <div className="min-w-0 rounded-xl border border-slate-200 bg-white p-5">
            <div className="flex items-center justify-between gap-2">
                <dt className="text-sm font-medium text-slate-600">{label}</dt>
                <div className="rounded-lg bg-indigo-50 p-2 text-indigo-600">
                    <Icon size={19} aria-hidden="true" />
                </div>
            </div>
            <dd className="mt-4">
                <p className="text-2xl font-bold wrap-anywhere text-slate-900">{value}</p>
                <p className="mt-1 text-sm text-slate-600">{detail}</p>
            </dd>
        </div>
    )
}
