import { Fragment, useEffect, useState, type ClipboardEvent, type RefObject } from 'react'
import { BookOpen, LockKeyhole, Save, X, ArrowRight, ArrowDown, ArrowUp, ArrowUpDown, Database } from 'lucide-react'
import type { Catalog, Table, Edit, TableRow } from '../shared/model'
import { fieldNames, fieldType, validate, relations } from '../shared/schema'
import { DetailRow, ExpandRow, groupsFor, RowLink } from './SubTable'
import { Modal, CopyPath, Filter, matches, tableName } from './ui'

interface Props {
    data: Catalog
    path: string
    dirty: RefObject<boolean>
    busy: RefObject<boolean>
    loading: boolean
    update: (tables: Table[]) => void
}
export function Master(props: Props) {
    const { data, path } = props
    const [query, setQuery] = useState('')
    const selected = data.tables.find((table) => table.key === path.split('/')[0]) ?? data.tables[0]
    const tables = data.tables.filter((table) =>
        matches([table.title, table.key, tableName(table.key), table.path].join(' '), query),
    )
    return (
        <div className="master-workspace">
            <section className="panel library master-library" aria-label="マスターテーブル一覧">
                <Filter value={query} set={setQuery} placeholder="テーブルを検索" />
                <p className="master-list-count" aria-live="polite">
                    {tables.length} / {data.tables.length} テーブル
                </p>
                <div>
                    {tables.map((table) => (
                        <a
                            key={table.key}
                            href={'#master/' + table.key}
                            className={table === selected ? 'current' : undefined}
                            aria-current={table === selected ? 'page' : undefined}
                        >
                            <Database size={16} />
                            <div>
                                <strong>{table.title}</strong>
                                <small>{tableName(table.key)}</small>
                            </div>
                            <span className="master-row-count">{table.rows.length} 件</span>
                        </a>
                    ))}
                    {!tables.length && <p className="empty">一致するテーブルがありません</p>}
                </div>
            </section>
            <div className="master-content">
                <MasterEditor {...props} key={path} />
            </div>
        </div>
    )
}

function MasterEditor({ data, path, dirty, busy, loading, update }: Props) {
    const [key, focus] = path.split('/')
    const [expanded, expand] = useState<string[]>([])
    useEffect(() => {
        if (focus) document.querySelector('tr.focused')?.scrollIntoView({ block: 'nearest' })
    }, [focus])
    const table = data.tables.find((t) => t.key === key) || data.tables[0]
    const [edits, set] = useState<Edit[]>([])
    const [gridError, setGridError] = useState('')
    const rows = [...table.rows].sort((a, b) => a._id.localeCompare(b._id, undefined, { numeric: true }))
    const changeCount = edits.length
    const [review, show] = useState(false)
    const [saving, wait] = useState(false)
    const [error, fail] = useState('')
    const [saved, success] = useState(false)
    useEffect(() => {
        set([])
        show(false)
        dirty.current = false
    }, [data, dirty])
    const [sort, setSort] = useState<{ field: string; direction: 'ascending' | 'descending' }>()
    const [filters, setFilters] = useState<Record<string, string>>({})
    const activeFilters = Object.entries(filters).filter(([, value]) => value.trim())
    const visibleRows = rows
        .map((row, index) => ({ row, index }))
        .filter(({ row }) =>
            activeFilters.every(([field, query]) =>
                String(row[field] ?? '')
                    .toLocaleLowerCase()
                    .includes(query.trim().toLocaleLowerCase()),
            ),
        )
    if (sort) {
        const kind = fieldType(table.key, sort.field, table)
        visibleRows.sort(({ row: left }, { row: right }) => {
            const a = String(left[sort.field] ?? '')
            const b = String(right[sort.field] ?? '')
            const order =
                kind === 'int' || kind === 'float' || kind === 'number'
                    ? Number(a) - Number(b)
                    : a.localeCompare(b, 'ja', { numeric: true, sensitivity: 'base' })
            return sort.direction === 'ascending' ? order : -order
        })
    }
    function toggleSort(field: string) {
        if (sort?.field !== field) setSort({ field, direction: 'ascending' })
        else if (sort.direction === 'ascending') setSort({ field, direction: 'descending' })
        else setSort(undefined)
    }
    const fields = Array.from(new Set(rows.flatMap((row) => Object.keys(row))))
    const groups = rows.map((row) => groupsFor(row, table.key, data.tables))
    const spec = data.pages.find((p) => p.path.endsWith('master-data-battle-' + table.key + '.md'))
    function storeEdits(next: Edit[]) {
        dirty.current = !!next.length
        set(next)
        success(false)
        fail('')
    }
    function paste(event: ClipboardEvent, id: string, field: string) {
        const text = event.clipboardData.getData('text/plain')
        if (!/[\t\n\r]/.test(text)) return
        if (field === '_description' && !text.includes('\t')) return
        event.preventDefault()
        const start = visibleRows.findIndex(({ row }) => row._id === id)
        const column = fields.indexOf(field)
        const pasted = text
            .replace(/\r\n?/g, '\n')
            .replace(/\n$/, '')
            .split('\n')
            .map((line) => line.split('\t'))
        if (
            start < 0 ||
            start + pasted.length > visibleRows.length ||
            pasted.some((line) => column + line.length > fields.length)
        ) {
            setGridError('貼り付け範囲が表からはみ出しています')
            return
        }
        let next = [...edits]
        for (const [offset, line] of pasted.entries()) {
            const row = visibleRows[start + offset].row
            for (const [position, value] of line.entries()) {
                const target = fields[column + position]
                if (fieldType(table.key, target, table) === 'fixed' || typeof row[target] !== 'string') {
                    setGridError('貼り付け範囲に編集できないセルがあります')
                    return
                }
                next = next.filter((edit) => edit.id !== row._id || edit.field !== target)
                if (value !== row[target]) next.push({ id: row._id, field: target, value })
            }
        }
        setGridError('')
        storeEdits(next)
    }
    function change(id: string, field: string, original: string, value: string) {
        const next = edits.filter((e) => e.id !== id || e.field !== field)
        if (value !== original) next.push({ id, field, value })
        storeEdits(next)
    }
    async function save() {
        if (busy.current) return
        busy.current = true
        wait(true)
        fail('')
        try {
            const response = await fetch('/api/table', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
                    key: table.key,
                    revision: table.revision,
                    edits,
                }),
            })
            const result = await response.json()
            if (!response.ok) {
                fail(result.message)
                return
            }
            update(result.tables)
            success(true)
        } catch {
            fail('通信エラーが発生しました。ファイルの保存状態を確認してください。')
        } finally {
            wait(false)
            busy.current = false
        }
    }
    function cell(row: TableRow, field: string, index: number) {
        const original = row[field]
        if (typeof original !== 'string')
            return (
                <td key={field} className="fixed">
                    {Array.isArray(original) ? original.length + ' 件' : original ? '詳細' : '—'}
                </td>
            )
        const open = expanded.includes(row._id)
        const target = relations[table.key]?.[field]
        const kind = fieldType(table.key, field, table)
        const edit = edits.find((e) => e.id === row._id && e.field === field)
        const value = edit ? edit.value : original
        const label = row._id + ' ' + (fieldNames[field] ?? field.slice(1))
        const issue = (edit || target) && validate(table.key, field, value, data.tables)
        const input = {
            value,
            'aria-label': label,
            title: issue || label,
            onPaste: (event: ClipboardEvent) => paste(event, row._id, field),
            disabled: saving || loading,
            onChange: (e: { target: { value: string } }) => change(row._id, field, original, e.target.value),
        }
        return (
            <td key={field} className={issue ? 'invalid' : edit ? 'changed' : kind} title={issue || value}>
                {field === '_id' && (
                    <ExpandRow
                        groups={groups[index]}
                        open={open}
                        toggle={() => expand(open ? expanded.filter((id) => id !== row._id) : [...expanded, row._id])}
                    />
                )}
                {kind === 'fixed' ? (
                    value || '—'
                ) : kind === 'reference' ? (
                    <div className="refCell">
                        <select {...input}>
                            {issue && <option value={value}>{value} (不明)</option>}
                            {data.tables
                                .find((t) => t.key === target)
                                ?.rows.map((r) => (
                                    <option value={r._id} key={r._id}>
                                        {r._id}
                                    </option>
                                ))}
                        </select>
                        {!issue && <RowLink target={target} id={value} dirty={!!changeCount} />}
                    </div>
                ) : field === '_description' ? (
                    <textarea {...input} />
                ) : (
                    <input className={kind} {...input} inputMode={kind === 'text' ? 'text' : 'decimal'} />
                )}
            </td>
        )
    }
    const invalid = edits.find((e) => validate(table.key, e.field, e.value, data.tables))
    return (
        <>
            <div className="heading">
                <h1>{table.title}</h1>
                {saved && <span role="status">ファイルに保存しました</span>}
                {!!changeCount && (
                    <button
                        className="btn"
                        disabled={saving || loading}
                        onClick={() => {
                            set([])
                            setGridError('')
                            dirty.current = false
                        }}
                    >
                        変更を取り消す
                    </button>
                )}
                <button
                    className="primary btn"
                    disabled={!changeCount || !!invalid || saving || loading}
                    onClick={() => show(true)}
                >
                    変更を確認 {changeCount > 0 && '(' + changeCount + ')'}
                </button>
            </div>
            <section className="panel editor">
                <header>
                    <h2>{tableName(table.key)}</h2>
                    {spec && (
                        <a href={'#docs/' + spec.path}>
                            <BookOpen />
                            定義書
                        </a>
                    )}
                </header>
                <div className="toolbar">
                    <small>{table.path}</small>
                    <CopyPath path={table.path} />
                    <span aria-live="polite">
                        {visibleRows.length} / {rows.length} 件
                    </span>
                    {!!activeFilters.length && (
                        <button className="btn" onClick={() => setFilters({})}>
                            絞り込みを解除
                        </button>
                    )}
                </div>
                {gridError && (
                    <p role="alert" className="error">
                        {gridError}
                    </p>
                )}
                <div className="gridScroll">
                    <table>
                        <thead>
                            <tr>
                                {fields.map((field) => {
                                    const label = fieldNames[field] || field
                                    const direction = sort?.field === field ? sort.direction : undefined
                                    const SortIcon =
                                        direction === 'ascending'
                                            ? ArrowUp
                                            : direction === 'descending'
                                              ? ArrowDown
                                              : ArrowUpDown
                                    return (
                                        <th key={field} scope="col" aria-sort={direction}>
                                            <button
                                                className="column-sort"
                                                onClick={() => toggleSort(field)}
                                                aria-label={label + 'で並べ替え'}
                                            >
                                                {fieldType(table.key, field, table) === 'fixed' && (
                                                    <LockKeyhole size={12} />
                                                )}
                                                {label}
                                                <SortIcon size={13} />
                                            </button>
                                            <small>{field.slice(1)}</small>
                                            <input
                                                className="column-filter"
                                                type="search"
                                                aria-label={label + 'を絞り込み'}
                                                placeholder="絞り込み"
                                                value={filters[field] ?? ''}
                                                onChange={(event) =>
                                                    setFilters({ ...filters, [field]: event.target.value })
                                                }
                                            />
                                        </th>
                                    )
                                })}
                            </tr>
                        </thead>
                        <tbody>
                            {visibleRows.map(({ row, index }) => (
                                <Fragment key={row._id}>
                                    <tr className={row._id === focus ? 'focused' : ''}>
                                        {fields.map((f) => cell(row, f, index))}
                                    </tr>
                                    {expanded.includes(row._id) && (
                                        <DetailRow
                                            groups={groups[index]}
                                            columns={fields.length}
                                            dirty={!!edits.length}
                                        />
                                    )}
                                </Fragment>
                            ))}
                            {!visibleRows.length && (
                                <tr>
                                    <td colSpan={Math.max(1, fields.length)}>条件に一致する行がありません</td>
                                </tr>
                            )}
                        </tbody>
                    </table>
                </div>
                {groups.some((items) => items.length > 0) && (
                    <div className="detailHint">ID 横の矢印で子テーブル・参照元を展開できます。</div>
                )}
                <p className={invalid ? 'error' : ''}>
                    {invalid
                        ? invalid.id +
                          ' · ' +
                          fieldNames[invalid.field] +
                          '　' +
                          validate(table.key, invalid.field, invalid.value, data.tables)
                        : fields.every((f) => fieldType(table.key, f, table) === 'fixed')
                          ? 'この表の ID と素材キーは読み取り専用です。'
                          : 'セルを選択して編集できます。保存するとプロジェクトのマスターファイルに反映されます。'}
                </p>
            </section>
            {review && (
                <Modal
                    label="変更の確認"
                    close={() => {
                        if (!saving) show(false)
                    }}
                >
                    <header>
                        <h2>{table.title}の変更を確認</h2>
                        <button className="icon" title="閉じる" disabled={saving} onClick={() => show(false)}>
                            <X />
                        </button>
                    </header>
                    <div className="diff">
                        {edits.map((e) => (
                            <div key={e.id + e.field}>
                                <strong>
                                    {e.id} · {fieldNames[e.field] ?? e.field.slice(1)}
                                </strong>
                                <span>{String(rows.find((r) => r._id === e.id)?.[e.field] || '空欄')}</span>
                                <ArrowRight />
                                <b>{e.value || '空欄'}</b>
                            </div>
                        ))}
                    </div>
                    {error && (
                        <p role="alert" className="error">
                            {error}
                        </p>
                    )}
                    <div className="toolbar">
                        <span className="spacer" />
                        <button className="btn" disabled={saving} onClick={() => show(false)}>
                            戻る
                        </button>
                        <button disabled={saving} className="btn primary" onClick={save}>
                            <Save />
                            {saving ? '保存中…' : 'ファイルに保存'}
                        </button>
                    </div>
                </Modal>
            )}
        </>
    )
}
