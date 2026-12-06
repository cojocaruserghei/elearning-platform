export function PlaceholderPage({ title }: { title: string }) {
    return (
        <div className="mx-auto max-w-7xl">
            <h2 className="text-2xl font-semibold text-slate-900">{title}</h2>
            <p className="mt-2 text-sm text-slate-500">
                This page is under development.
            </p>
        </div>
    )
}
