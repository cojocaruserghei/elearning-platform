import { MarkdownContent } from '../../../components/ui/MarkdownContent'
import type { FaqItem } from '../types'

/** Readers' FAQ: one `<details>` per entry; the answer is Markdown (research R11). */
export function FaqAccordion({ items }: { items: FaqItem[] }) {
    return (
        <div className="divide-y divide-slate-100 rounded-xl border border-slate-200 bg-white">
            {items.map(item => (
                <details key={item.id} className="group px-4 py-3">
                    <summary className="cursor-pointer list-none font-medium text-slate-900 marker:hidden">
                        <span className="mr-2 inline-block text-slate-400 transition-transform group-open:rotate-90" aria-hidden="true">›</span>
                        {item.question}
                    </summary>
                    <MarkdownContent className="mt-2 pl-5">{item.answer}</MarkdownContent>
                </details>
            ))}
        </div>
    )
}
