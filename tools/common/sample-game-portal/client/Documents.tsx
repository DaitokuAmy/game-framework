import { lazy, Suspense, useEffect, useRef, useState, type RefObject } from 'react'
import Markdown from 'react-markdown'
import gfm from 'remark-gfm'
import slug from 'rehype-slug'
import {
    Pencil,
    Bookmark,
    ArrowRight,
    Columns3,
    ArrowLeft,
    CheckCircle2,
    Circle,
    ChevronRight,
    Folder,
    FolderOpen,
} from 'lucide-react'
import { taskSections, type Catalog, type Page, type StoryTask } from '../shared/model'
import { areas, area, docs, artUrl, Filter, CopyPath, DocIcon, matches } from './ui'

const DocumentEditor = lazy(() => import('./DocumentEditor'))
let diagramId = 0
function Diagram({ source }: { source: string }) {
    const [svg, set] = useState('')
    useEffect(() => {
        let active = true
        async function render() {
            const { default: mermaid } = await import('mermaid')
            mermaid.initialize({
                startOnLoad: false,
                theme: 'dark',
                securityLevel: 'strict',
                suppressErrorRendering: true,
            })
            const result = await mermaid.render('diagram' + diagramId++, source)
            if (active) set(result.svg)
        }
        render().catch(() => set(''))
        return () => {
            active = false
        }
    }, [source])
    return svg ? <div className="diagram" dangerouslySetInnerHTML={{ __html: svg }} /> : <pre>{source}</pre>
}
function localLink(from: string, to: string, data: Catalog) {
    if (/^https?:\/\//i.test(to)) return to
    try {
        const url = new URL(to, 'http://local/' + from)
        if (url.origin !== 'http://local') return
        const path = decodeURIComponent(url.pathname.slice(1)).replace(/\/$/, '')
        const page = data.pages.find((p) => p.path === path || p.path === path + '/README.md')
        if (page) return '#docs/' + page.path + url.hash
        if (data.art.some((a) => a.path === path)) return '#art/' + path
        const table = data.tables.find((t) => t.path === path)
        if (table) return '#master/' + table.key
    } catch {
        return
    }
}
function Reader({
    page,
    data,
    anchor,
    urls,
}: {
    page: Page
    data: Catalog
    anchor: string
    urls?: Map<string, string>
}) {
    const ref = useRef<HTMLElement>(null)
    useEffect(() => {
        ref.current?.scrollTo(0, 0)
        if (anchor) document.getElementById(anchor)?.scrollIntoView()
    }, [page.path, anchor])
    return (
        <article ref={ref} className="markdown">
            <Markdown
                remarkPlugins={[gfm]}
                rehypePlugins={[slug]}
                components={{
                    a: ({ href, children }) => {
                        const link = localLink(page.path, href || '', data)
                        return link ? (
                            <a href={link} target={link.startsWith('http') ? '_blank' : undefined} rel="noreferrer">
                                {children}
                            </a>
                        ) : (
                            <span title={href}>{children}</span>
                        )
                    },
                    img: ({ src, alt }) => {
                        if (typeof src !== 'string') return null
                        if (urls?.has(src)) return <img src={urls.get(src)} alt={alt} />
                        const link = localLink(page.path, src, data)
                        const item = data.art.find((a) => a.path === link?.slice(5))
                        return item ? <img alt={alt} src={artUrl(item)} /> : <span>{alt}</span>
                    },
                    pre: ({ node, children }) => {
                        const code = node?.children[0]
                        if (
                            code?.type === 'element' &&
                            String(code.properties.className).includes('language-mermaid') &&
                            code.children[0]?.type === 'text'
                        )
                            return <Diagram source={code.children[0].value} />
                        return <pre>{children}</pre>
                    },
                }}
            >
                {page.body}
            </Markdown>
        </article>
    )
}

interface DocumentFolder {
    folders: Map<string, DocumentFolder>
    pages: Page[]
}

function DocumentTree({ pages, selected, searching }: { pages: Page[]; selected?: string; searching: boolean }) {
    const [expanded, setExpanded] = useState<Record<string, boolean>>({})
    useEffect(() => {
        if (!selected) return
        const parts = selected.split('/').slice(0, -1)
        setExpanded((previous) => ({
            ...previous,
            ...Object.fromEntries(parts.map((_, index) => [parts.slice(0, index + 1).join('/'), true])),
        }))
    }, [selected])

    const root: DocumentFolder = { folders: new Map(), pages: [] }
    for (const page of pages) {
        let folder = root
        for (const name of page.path.split('/').slice(0, -1)) {
            if (!folder.folders.has(name)) folder.folders.set(name, { folders: new Map(), pages: [] })
            folder = folder.folders.get(name)!
        }
        folder.pages.push(page)
    }

    function renderFolder(folder: DocumentFolder, parent: string) {
        return (
            <ul>
                {[...folder.folders]
                    .sort(([a], [b]) => a.localeCompare(b))
                    .map(([name, child]) => {
                        const key = parent ? parent + '/' + name : name
                        const open =
                            expanded[key + (searching ? ':search' : '')] ??
                            (searching || ['docs', 'notes'].includes(key))
                        const Icon = open ? FolderOpen : Folder
                        return (
                            <li key={key}>
                                <button
                                    type="button"
                                    className="tree-folder"
                                    aria-expanded={open}
                                    title={key}
                                    onClick={() =>
                                        setExpanded((previous) => ({
                                            ...previous,
                                            [key + (searching ? ':search' : '')]: !open,
                                        }))
                                    }
                                >
                                    <ChevronRight size={13} />
                                    <Icon size={16} />
                                    <span>{name}</span>
                                </button>
                                {open && renderFolder(child, key)}
                            </li>
                        )
                    })}
                {[...folder.pages]
                    .sort((a, b) => a.title.localeCompare(b.title, 'ja'))
                    .map((page) => (
                        <li key={page.path}>
                            <a
                                className={selected === page.path ? 'current' : ''}
                                aria-current={selected === page.path ? 'page' : undefined}
                                href={'#docs/' + page.path}
                                title={page.title + ' · ' + page.path}
                            >
                                <DocIcon page={page} />
                                <strong>{page.title}</strong>
                            </a>
                        </li>
                    ))}
            </ul>
        )
    }
    return <div className="document-tree">{renderFolder(root, '')}</div>
}

interface DocumentProps {
    data: Catalog
    path: string
    pins: string[]
    pin: (path: string) => void
    busy: RefObject<boolean>
    dirty: RefObject<boolean>
    loading: boolean
    update: (data: Catalog) => void
}
export function Documents({ data, path, pins, pin, busy, dirty, loading, update }: DocumentProps) {
    const [editing, edit] = useState(false)
    const [saved, showSaved] = useState(false)
    useEffect(() => {
        edit(false)
    }, [path, data])
    useEffect(() => {
        showSaved(false)
    }, [path])
    useEffect(() => {
        if (!saved) return
        const timer = setTimeout(() => showSaved(false), 3000)
        return () => clearTimeout(timer)
    }, [saved])
    const [query, set] = useState('')
    const [category, select] = useState('')
    const [target, anchor] = path.split('#')
    const pages = docs(data)
    const filtered = pages.filter(
        (p) => (!category || area(p.path) === category) && matches(p.path + ' ' + p.body, query),
    )
    const page = target ? data.pages.find((p) => p.path === target) : filtered[0]
    const pinned = !!page && pins.includes(page.path)
    const external = target && page && !pages.includes(page)
    if (editing && page)
        return (
            <Suspense fallback="エディターを準備中…">
                <DocumentEditor
                    page={page}
                    busy={busy}
                    dirty={dirty}
                    close={() => edit(false)}
                    saved={(next) => {
                        edit(false)
                        update(next)
                        showSaved(true)
                        if (!target) location.hash = 'docs/' + page.path
                    }}
                    preview={(body, urls) => <Reader page={{ ...page, body }} data={data} anchor="" urls={urls} />}
                />
            </Suspense>
        )
    return (
        <div className={'reader panel' + (target ? ' reading' : '')}>
            <section className="library">
                <Filter value={query} set={set} placeholder="タイトル・本文を検索" />
                <select aria-label="文書の分類" value={category} onChange={(e) => select(e.target.value)}>
                    <option value="">すべての文書とノート</option>
                    {['planning', 'develop', 'art', 'common', 'notes'].map((k) => (
                        <option value={k} key={k}>
                            {areas[k]}
                        </option>
                    ))}
                </select>
                {filtered.length ? (
                    <DocumentTree pages={filtered} selected={page?.path} searching={!!query.trim()} />
                ) : (
                    <p className="empty">一致する文書はありません</p>
                )}
            </section>
            <section className="paper">
                <div className="toolbar">
                    <a
                        href={external && target.startsWith('backlog/') ? '#backlog' : '#docs'}
                        className={'icon ' + (external ? '' : 'back')}
                        title="一覧へ"
                    >
                        <ArrowLeft />
                    </a>
                    {page && (
                        <>
                            <small title={page.path}>{page.path}</small>
                            {saved && (
                                <span className="accent" role="status">
                                    保存済み
                                </span>
                            )}
                            <CopyPath path={page.path} />
                            <button
                                className={'icon ' + (pinned ? 'accent' : '')}
                                title={pinned ? 'ブックマークを解除' : 'ブックマークに追加'}
                                onClick={() => pin(page.path)}
                            >
                                <Bookmark fill={pinned ? 'currentColor' : 'none'} />
                            </button>
                            {!external && (
                                <button className="btn" disabled={loading} onClick={() => edit(true)}>
                                    <Pencil />
                                    編集
                                </button>
                            )}
                        </>
                    )}
                </div>
                {page ? (
                    <Reader key={page.path} page={page} data={data} anchor={anchor} />
                ) : (
                    <div className="empty">表示できる文書がありません</div>
                )}
            </section>
        </div>
    )
}
const taskLabels = new Map([
    ['todo', '未着手'],
    ['inProgress', '進行中'],
    ['blocked', '保留'],
    ['done', '完了'],
])

function TaskRow({ task }: { task: StoryTask }) {
    const { id, status, section, supportSections } = task
    return (
        <div className="row">
            {task.done ? <CheckCircle2 className="accent" /> : <Circle />}
            <div>
                {(id || section) && (
                    <small className="task-meta">
                        <span>
                            {id && `#${id} · `}
                            {taskLabels.get(status) ?? status}
                        </span>
                        {section && <strong>担当 {taskSections[section]}</strong>}
                        {!!supportSections?.length && (
                            <span className="task-support">協力 {supportSections.map((key) => taskSections[key]).join('・')}</span>
                        )}
                    </small>
                )}
                {task.title}
            </div>
        </div>
    )
}

export function Backlog({ data }: { data: Catalog }) {
    const { stories } = data
    const states = Array.from(new Set(['未着手', '進行中', '保留', '完了', ...stories.map((s) => s.status)]))
    return (
        <>
            <div className="heading">
                <h1>PBI・タスク</h1>
                <a className="btn" href="#docs/backlog/README.md#pbi-の追加">
                    PBI の追加ルール
                    <ArrowRight />
                </a>
            </div>
            {!stories.length ? (
                <section className="panel empty">
                    <Columns3 size={40} />
                    <h2>登録済みの PBI はありません</h2>
                    <p>backlog/sample-game/ に登録した PBI とタスクの進捗がここに表示されます。</p>
                    <a href="#docs/backlog/sample-game/README.md">バックログを開く</a>
                </section>
            ) : (
                <div className="board">
                    {states.map((status) => {
                        const group = stories.filter((s) => s.status === status)
                        return (
                            <section key={status}>
                                <h2>
                                    {status} · {group.length}
                                </h2>
                                {group.map((s) => (
                                    <div className="panel story" key={s.path}>
                                        <small>
                                            PBI-{s.id}　優先度 {s.priority}
                                        </small>
                                        <a href={'#docs/' + s.path}>{s.title}</a>
                                        {s.taskError && <p role="alert">{s.taskError}</p>}
                                        {!!s.tasks.length && (
                                            <>
                                                <strong>
                                                    タスク {s.tasks.filter((t) => t.done).length} / {s.tasks.length}
                                                </strong>
                                                {s.tasks.map((task, i) => (
                                                    <TaskRow key={task.id ?? i} task={task} />
                                                ))}
                                            </>
                                        )}
                                    </div>
                                ))}
                            </section>
                        )
                    })}
                </div>
            )}
        </>
    )
}
