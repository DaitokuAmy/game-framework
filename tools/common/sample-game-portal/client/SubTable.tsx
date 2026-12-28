import { Fragment, useState } from 'react'
import { ArrowUpRight, ChevronRight } from 'lucide-react'
import type { Cell, SubRow, Table } from '../shared/model'
import { fieldNames, relations } from '../shared/schema'
import { tableName } from './ui'

export function RowLink({ target, id, dirty, label }: { target: string; id: string; dirty: boolean; label?: string }) {
    const title = tableName(target) + ' / ' + id + ' を開く' + (dirty ? '（別タブ）' : '')
    return (
        <a
            className="rowLink"
            aria-label={title}
            title={title}
            href={'#master/' + target + '/' + encodeURIComponent(id)}
            target={dirty ? '_blank' : undefined}
            rel="noreferrer"
        >
            {label}
            <ArrowUpRight size={16} />
        </a>
    )
}

interface Group {
    title: string
    source?: string
    rows: SubRow[]
}

function nestedGroups(row: SubRow): Group[] {
    const groups: Group[] = []
    for (const [field, value] of Object.entries(row)) {
        if (!value || typeof value === 'string') continue
        const items = Array.isArray(value) ? value : [value]
        const rows = items.map((item) =>
            item && typeof item === 'object' && !Array.isArray(item) ? item : { 値: item },
        )
        groups.push({ title: fieldNames[field] || field, rows })
    }
    return groups
}

export function groupsFor(row: SubRow, key: string, tables: Table[]) {
    const groups = nestedGroups(row)
    for (const source of tables) {
        const fields = Object.entries(relations[source.key] ?? {})
            .filter(([, target]) => target === key)
            .map(([field]) => field)
        if (!fields.length) continue
        const rows = source.rows.filter((r) => fields.some((field) => r[field] === row._id))
        if (rows.length) groups.push({ title: '参照元 · ' + source.title, source: source.key, rows })
    }
    return groups
}

export function ExpandRow({ groups, open, toggle }: { groups: Group[]; open: boolean; toggle: () => void }) {
    if (!groups.length) return null
    const title = groups.map((group) => group.title + ' ' + group.rows.length + '件').join(' / ')
    return (
        <button className="expandRow" title={title} aria-label={title} aria-expanded={open} onClick={toggle}>
            <ChevronRight size={15} />
            {groups.reduce((sum, group) => sum + group.rows.length, 0)}
        </button>
    )
}

function valueCell(value: Cell, field: string, source: string | undefined, dirty: boolean) {
    if (!value) return '—'
    if (typeof value !== 'string') return Array.isArray(value) ? value.length + ' 件' : '詳細'
    const target = source && (field === '_id' ? source : relations[source]?.[field])
    return target ? <RowLink id={value} target={target} dirty={dirty} label={value} /> : value
}

function SubTable({ group, dirty }: { group: Group; dirty: boolean }) {
    const [expanded, set] = useState<number[]>([])
    const fields = Array.from(new Set(group.rows.flatMap((row) => Object.keys(row))))
    return (
        <section className="subtable">
            <h3>
                {group.title}
                <small>{group.rows.length} 件</small>
            </h3>
            {!!group.rows.length && (
                <div className="gridScroll">
                    <table>
                        <thead>
                            <tr>
                                {fields.map((f) => (
                                    <th key={f}>{fieldNames[f] || f}</th>
                                ))}
                            </tr>
                        </thead>
                        <tbody>
                            {group.rows.map((row, index) => {
                                const groups = nestedGroups(row)
                                const open = expanded.includes(index)
                                return (
                                    <Fragment key={index}>
                                        <tr>
                                            {fields.map((field, column) => (
                                                <td className="fixed" key={field}>
                                                    {column === 0 && (
                                                        <ExpandRow
                                                            groups={groups}
                                                            open={open}
                                                            toggle={() =>
                                                                set(
                                                                    open
                                                                        ? expanded.filter((i) => i !== index)
                                                                        : [...expanded, index],
                                                                )
                                                            }
                                                        />
                                                    )}
                                                    {valueCell(row[field], field, group.source, dirty)}
                                                </td>
                                            ))}
                                        </tr>
                                        {open && <DetailRow groups={groups} columns={fields.length} dirty={dirty} />}
                                    </Fragment>
                                )
                            })}
                        </tbody>
                    </table>
                </div>
            )}
        </section>
    )
}

export function DetailRow({ groups, columns, dirty }: { groups: Group[]; columns: number; dirty: boolean }) {
    return (
        <tr>
            <td className="details" colSpan={columns}>
                <div>
                    {groups.map((group) => (
                        <SubTable key={group.title} group={group} dirty={dirty} />
                    ))}
                </div>
            </td>
        </tr>
    )
}
