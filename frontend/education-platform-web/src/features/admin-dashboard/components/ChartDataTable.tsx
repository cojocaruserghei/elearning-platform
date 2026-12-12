interface ChartDataTableProps {
    caption: string
    columns: string[]
    /** One row per mark of the chart; the first cell names it. */
    rows: string[][]
}

/** A chart's values as a table (028 FR-013). */
export function ChartDataTable({ caption, columns, rows }: ChartDataTableProps) {
    return (
        // Focusable, so a long table scrolls with the keyboard too.
        <div
            role="group"
            aria-label={caption}
            tabIndex={0}
            className="max-h-80 overflow-auto rounded-lg border border-slate-200 focus-visible:outline-2 focus-visible:outline-indigo-600"
        >
            <table className="w-full text-sm">
                <caption className="sr-only">{caption}</caption>
                <thead className="sticky top-0 bg-slate-50 text-slate-600">
                    <tr>
                        {columns.map((column, index) => (
                            <th
                                key={column}
                                scope="col"
                                className={`px-2 py-2 sm:px-4 font-medium ${index === 0 ? 'text-left' : 'text-right'}`}
                            >
                                {column}
                            </th>
                        ))}
                    </tr>
                </thead>
                <tbody className="divide-y divide-slate-100 text-slate-800">
                    {rows.map(([name, ...values]) => (
                        <tr key={name}>
                            <th scope="row" className="px-2 py-2 sm:px-4 text-left font-normal">{name}</th>
                            {values.map((value, index) => (
                                <td key={columns[index + 1]} className="px-2 py-2 sm:px-4 text-right tabular-nums">{value}</td>
                            ))}
                        </tr>
                    ))}
                </tbody>
            </table>
        </div>
    )
}
