import { MarkdownContent } from '../../../components/ui/MarkdownContent'
import { showLinked } from '../../../lib/show-linked'
import type { FaqItem } from '../types'

/** Readers' FAQ: one `<details>` per entry; the answer is Markdown (research R11). A link can open one (029). */
export function FaqAccordion({ items, linkedId = null }: { items: FaqItem[]; linkedId?: string | null }) {
    return (
        <div className="divide-y divide-slate-100 rounded-xl border border-slate-200 bg-white">
            {items.map(item => (
                <details key={item.id} open={item.id === linkedId || undefined} className="group px-4 py-3">
                    <summary
                        ref={item.id === linkedId ? showLinked : undefined}
                        className="cursor-pointer list-none font-medium text-slate-900 marker:hidden"
                    >
                        <span className="mr-2 inline-block text-slate-400 transition-transform group-open:rotate-90" aria-hidden="true">›</span>
                        {item.question}
                    </summary>
                    <MarkdownContent className="mt-2 pl-5">{item.answer}</MarkdownContent>
                </details>
            ))}
        </div>
    )
}
