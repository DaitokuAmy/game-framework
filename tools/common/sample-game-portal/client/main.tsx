import { useEffect, useState, useRef } from 'react'
import { createRoot } from 'react-dom/client'
import {
    ArrowRight,
    ArrowUpRight,
    Bookmark,
    ChevronLeft,
    ChevronRight,
    GitBranch,
    PanelLeft,
    RefreshCw,
    Search,
    Box,
    Expand,
    Menu,
    FileText,
} from 'lucide-react'
import '@fontsource-variable/inter/index.css'
import type { Catalog } from '../shared/model'
import { sections, docs, assets, area, areas, DocIcon, artUrl, date, SearchAll, filename, isImage } from './ui'
import { Documents, Backlog } from './Documents'
import { Gallery } from './Gallery'
import { Master } from './Master'
import { AssetRegistry } from './AssetRegistry'
import { Records, RecordEditorDirectory, recordEditors } from './Records'
import './style.css'

function Dashboard({ data }: { data: Catalog }) {
    const [slide, setSlide] = useState(0)
    const art = assets(data)
    const pages = docs(data)
    const slides = art
        .filter((a) => a.category === 'concept-art' && isImage(a))
        .sort((a, b) => (b.path.match(/v(\d+)/)?.[1] || '1').localeCompare(a.path.match(/v(\d+)/)?.[1] || '1'))
    const cover = slides[slide % slides.length]
    const picks = [
        'character/0002/turnaround/base-body-01',
        'battle-v2.png',
        'character/0001/turnaround/backpack-01',
        'goggles-headset-01',
        'character/0001/turnaround/base-body-02',
        'battle-v3.png',
    ]
    const preview = Array.from(
        new Set([...picks.map((key) => art.find((a) => a.path.includes(key))), ...art.filter(isImage)]),
    )
        .filter((a) => !!a)
        .slice(0, 6)
    const counts = [pages.length, art.length, data.tables.length, data.stories.length]
    const units = ['件', '点', 'テーブル', '件']
    return (
        <div className="dashboard">
            <section className="hero">
                {cover && <img src={artUrl(cover)} alt={filename(cover.path)} />}
                <div className="project">
                    <span className="eyebrow">PROJECT OVERVIEW</span>
                    <h1>SampleGame</h1>
                    <div className="row meta">
                        <Box />
                        {'Unity ' + data.unity}
                        {data.branch && (
                            <>
                                <i />
                                <GitBranch />
                                {data.branch}
                            </>
                        )}
                    </div>
                </div>
                {cover && (
                    <>
                        <a className="icon expand" title="全体をプレビュー" href={'#art/' + cover.path}>
                            <Expand />
                        </a>
                        <div className="carousel row">
                            {slides.map((s, i) => (
                                <button
                                    key={s.path}
                                    aria-label={filename(s.path)}
                                    className={s === cover ? 'active' : ''}
                                    onClick={() => setSlide(i)}
                                />
                            ))}
                            <button
                                className="icon"
                                title="前の画像"
                                onClick={() => setSlide((slide + slides.length - 1) % slides.length)}
                            >
                                <ChevronLeft />
                            </button>
                            <button
                                className="icon"
                                title="次の画像"
                                onClick={() => setSlide((slide + 1) % slides.length)}
                            >
                                <ChevronRight />
                            </button>
                        </div>
                    </>
                )}
            </section>
            <div className="stats">
                {sections
                    .filter((section) => ['docs', 'art', 'master', 'backlog'].includes(section.key))
                    .map(({ key, icon: Icon, label }, i) => (
                        <a className={'panel stat ' + key} href={'#' + key} key={key}>
                            <span className="tile">
                                <Icon />
                            </span>
                            <div>
                                <span>{label}</span>
                                <strong>
                                    {counts[i]}
                                    <small>{units[i]}</small>
                                </strong>
                            </div>
                            <ArrowUpRight />
                        </a>
                    ))}
            </div>
            <div className="columns">
                <section className="panel recent">
                    <header>
                        <h2>最近更新された文書</h2>
                        <a href="#docs">
                            すべて見る
                            <ArrowRight />
                        </a>
                    </header>
                    {pages.slice(0, 6).map((p) => (
                        <a key={p.path} href={'#docs/' + p.path} title={p.path}>
                            <DocIcon page={p} />
                            <span>{p.title}</span>
                            <em className={area(p.path)}>{areas[area(p.path)]}</em>
                            <time>{date(p.modified)}</time>
                        </a>
                    ))}
                </section>
                <section className="panel artwork">
                    <header>
                        <h2>アートプレビュー</h2>
                        <a href="#art">
                            すべて見る
                            <ArrowRight />
                        </a>
                    </header>
                    <div>
                        {preview.map((item) => (
                            <a key={item.path} href={'#art/' + item.path} title={item.path}>
                                <img src={artUrl(item, true)} alt={filename(item.path)} />
                            </a>
                        ))}
                    </div>
                </section>
            </div>
        </div>
    )
}

function route() {
    try {
        const path = decodeURIComponent(location.hash.slice(1))
        return (
            path.replace(/^(missions|enemies)(?=\/|$)/, 'master-edit/$1').replace(/^asset-list\/(?=docs\/)/, 'docs/') ||
            'home'
        )
    } catch {
        return 'home'
    }
}
function App() {
    const [data, setData] = useState<Catalog>()
    const [error, setError] = useState('')
    const [loading, setLoading] = useState(false)
    const [current, navigate] = useState(route)
    const [search, setSearch] = useState(false)
    const [collapsed, collapse] = useState(false)
    const [mobile, setMobile] = useState(false)
    const [saved, setSaved] = useState<string[] | null>(() => JSON.parse(localStorage.getItem('pins') || 'null'))
    const dirty = useRef(false)
    const busy = useRef(false)
    const main = useRef<HTMLElement>(null)
    function canLeave() {
        return !busy.current && (!dirty.current || confirm('未保存の変更を破棄しますか？'))
    }
    async function reload() {
        if (!canLeave()) return
        setLoading(true)
        try {
            const result = await fetch('/api/index')
            if (!result.ok) throw new Error()
            setData(await result.json())
            dirty.current = false
            setError('')
        } catch {
            setError('読み込みに失敗しました。サーバーとプロジェクトのファイルを確認してください。')
        } finally {
            setLoading(false)
        }
    }
    useEffect(() => {
        void reload()
    }, [])
    useEffect(() => {
        function change() {
            if (current === route()) return
            if (!canLeave()) {
                history.replaceState(null, '', '#' + current)
                return
            }
            dirty.current = false
            navigate(route())
            setMobile(false)
            setSearch(false)
            if (!current.startsWith('art') || !route().startsWith('art')) main.current?.scrollTo(0, 0)
        }
        function keyboard(e: KeyboardEvent) {
            if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
                e.preventDefault()
                if (!document.querySelector('dialog[open]')) setSearch(true)
            }
            if (e.key === 'Escape') setMobile(false)
        }
        function leave(e: BeforeUnloadEvent) {
            if (dirty.current || busy.current) e.preventDefault()
        }
        window.addEventListener('hashchange', change)
        window.addEventListener('keydown', keyboard)
        window.addEventListener('beforeunload', leave)
        return () => {
            window.removeEventListener('hashchange', change)
            window.removeEventListener('keydown', keyboard)
            window.removeEventListener('beforeunload', leave)
        }
    }, [current])
    if (!data)
        return (
            <div className="empty">
                {error || 'プロジェクトを読み込み中…'}
                {error && (
                    <button className="btn" onClick={reload}>
                        再試行
                    </button>
                )}
            </div>
        )
    const [section, ...parts] = current.split('/')
    const path = parts.join('/')
    const editor = section === 'master-edit' ? recordEditors.find((item) => item.key === parts[0]) : undefined
    const active = sections.find((s) => s.key === section) || sections[0]
    const pins =
        saved ??
        ['sample-game-battle-settings.md', 'sample-game-asset-list.md', 'sortie-ui.md']
            .map((key) => data.pages.find((p) => p.path.endsWith(key))?.path)
            .filter((p) => p !== undefined)
    function pin(target: string) {
        const next = pins.includes(target) ? pins.filter((path) => path !== target) : [...pins, target]
        setSaved(next)
        localStorage.setItem('pins', JSON.stringify(next))
    }
    return (
        <div className={'shell' + (collapsed ? ' compact' : '') + (mobile ? ' mobile' : '')}>
            {mobile && <button className="scrim" aria-label="閉じる" onClick={() => setMobile(false)} />}
            <aside>
                <a href="#home" className="brand" title="Dev Portal">
                    <span className="mark">
                        <i />
                        <i />
                        <i />
                    </span>
                    <b>Dev Portal</b>
                </a>
                <nav>
                    <h3>WORKSPACE</h3>
                    {sections.map((s) => (
                        <a
                            key={s.key}
                            href={'#' + s.key}
                            className={active === s ? 'selected' : ''}
                            title={s.label}
                            onClick={() => setMobile(false)}
                        >
                            <s.icon />
                            <span>{s.label}</span>
                        </a>
                    ))}
                </nav>
                <nav className="pins">
                    <h3>
                        <Bookmark />
                        ブックマーク
                    </h3>
                    {pins
                        .map((pin) => data.pages.find((p) => p.path === pin))
                        .map(
                            (p) =>
                                p && (
                                    <a key={p.path} href={'#docs/' + p.path} title={p.title}>
                                        <FileText />
                                        <span>{p.title.replace(/^SampleGame\s*(の\s*)?/, '')}</span>
                                    </a>
                                ),
                        )}
                    {!pins.length && <small>文書から追加できます</small>}
                </nav>
                <footer>
                    <i className={error ? 'offline' : ''} />
                    <span>{error ? '接続エラー' : 'ローカルサーバー'}</span>
                </footer>
            </aside>
            <div className="workspace">
                <div className="topbar">
                    <button className="icon desktop" title="サイドバーを開閉" onClick={() => collapse(!collapsed)}>
                        <PanelLeft />
                    </button>
                    <button className="icon hamburger" title="メニュー" onClick={() => setMobile(true)}>
                        <Menu />
                    </button>
                    <div className="crumb">
                        <a href="#home">SampleGame</a>
                        <ChevronRight />
                        {editor ? (
                            <>
                                <a href="#master-edit">{active.label}</a>
                                <ChevronRight />
                                <strong>{editor.title}</strong>
                            </>
                        ) : (
                            <strong>{active.label}</strong>
                        )}
                    </div>
                    <button className="search" aria-label="プロジェクト内を検索" onClick={() => setSearch(true)}>
                        <Search />
                        <span>プロジェクト内を検索</span>
                        <kbd>Ctrl K</kbd>
                    </button>
                    <button className="icon refresh" title="再読み込み" disabled={loading} onClick={reload}>
                        <RefreshCw className={loading ? 'spin' : ''} />
                    </button>
                </div>
                <main
                    ref={main}
                    className={section === 'master' || section === 'asset-list' ? 'wide-workspace' : undefined}
                >
                    {error && <p className="error">{error}</p>}
                    {active.key === 'home' && <Dashboard data={data} />}
                    {section === 'asset-list' && <AssetRegistry data={data} path={path} busy={busy} dirty={dirty} />}
                    {section === 'docs' && (
                        <Documents
                            key={section}
                            data={data}
                            path={path}
                            pins={pins}
                            pin={pin}
                            busy={busy}
                            dirty={dirty}
                            update={setData}
                            loading={loading}
                        />
                    )}
                    {section === 'art' && <Gallery data={data} path={path} />}
                    {section === 'master' && !data.tables.length && (
                        <p className="empty">マスターテーブルがありません。</p>
                    )}
                    {section === 'master' && !!data.tables.length && (
                        <Master
                            data={data}
                            path={path}
                            dirty={dirty}
                            busy={busy}
                            loading={loading}
                            update={(tables) => setData({ ...data, tables })}
                        />
                    )}
                    {section === 'master-edit' && !editor && <RecordEditorDirectory tables={data.tables} />}
                    {editor && (
                        <Records
                            key={current}
                            data={data}
                            path={parts.slice(1).join('/')}
                            kind={editor.kind}
                            dirty={dirty}
                            busy={busy}
                            update={(tables) => setData((previous) => previous && { ...previous, tables })}
                        />
                    )}
                    {section === 'backlog' && <Backlog data={data} />}
                </main>
            </div>
            {search && <SearchAll data={data} close={() => setSearch(false)} />}
        </div>
    )
}
createRoot(document.getElementById('root')!).render(<App />)
