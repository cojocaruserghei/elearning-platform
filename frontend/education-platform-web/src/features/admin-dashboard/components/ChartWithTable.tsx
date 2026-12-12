import { ChartColumn, Table2 } from 'lucide-react'
import { useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'

import { ChartDataTable } from './ChartDataTable'

interface ChartWithTableProps {
    /** Names the table and tells the toggles on the page apart. */
    title: string
    columns: string[]
    rows: string[][]
    children: ReactNode
}

/** A chart that can be switched to a table of the same values (028 FR-013). */
export function ChartWithTable({ title, columns, rows, children }: ChartWithTableProps) {
    const { t } = useTranslation()
    const [showTable, setShowTable] = useState(false)
    const Icon = showTable ? ChartColumn : Table2

    return (
        <div>
            {showTable ? <ChartDataTable caption={title} columns={columns} rows={rows} /> : children}

            <button
                type="button"
                onClick={() => setShowTable(value => !value)}
                className="mt-4 -ml-2 inline-flex items-center gap-2 rounded-lg px-2 py-1 text-sm font-medium text-indigo-600 hover:text-indigo-700"
            >
                <Icon size={16} aria-hidden="true" />
                {t(showTable ? 'adminDashboard.showChart' : 'adminDashboard.showTable')}
                <span className="sr-only">: {title}</span>
            </button>
        </div>
    )
}
