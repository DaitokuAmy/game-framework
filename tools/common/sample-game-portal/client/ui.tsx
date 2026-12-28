import { useEffect, useRef, useState, type ReactNode } from 'react'
import {
    X,
    Search,
    FileText,
    Image,
    Database,
    PanelsTopLeft,
    Columns3,
    Copy,
    Check,
    StickyNote,
    BookOpen,
    ClipboardList,
} from 'lucide-react'
import type { Artwork, Catalog, Page } from '../shared/model'

export const sections = [
    { key: 'home', label: 'ダッシュボード', icon: PanelsTopLeft },
    { key: 'docs', label: 'ドキュメント', icon: BookOpen },
    { key: 'art', label: 'アートソース', icon: Image },
    { key: 'asset-list', label: 'アセットリスト', icon: ClipboardList },
    { key: 'master', label: 'マスターテーブル', icon: Database },
    { key: 'master-edit', label: 'マスター編集', icon: FileText },
    { key: 'backlog', label: 'PBI・タスク', icon: Columns3 },
]
export const areas: Record<string, string> = {
    planning: '企画',
    develop: '開発',
    art: 'アート',
    common: '共通',
    notes: 'ノート',
    backlog: 'PBI',
    'art-source': '制作原本',
}
export const categoryNames: Record<string, string> = {
    'concept-art': 'コンセプトアート',
    character: 'キャラクター',
    ui: 'UI',
    prop: 'プロップ',
    enemy: '敵機',
    weapon: '武器',
    environment: '環境',
}
export const filename = (path: string) => path.split('/').at(-1)!
export const area = (path: string) => (path.startsWith('docs/') ? path.split('/')[1] : path.split('/')[0])
export const docs = (data: Catalog) => data.pages.filter((p) => /^(docs|notes)\//.test(p.path))
export const assets = (data: Catalog) => data.art.filter((a) => a.path.startsWith('art-source/'))
export const tableName = (key: string) =>
    key === 'machine-gun' ? 'BattleMachineGun' : key === 'laser' ? 'BattleLaser' :
    ['mission', 'enemy', 'stage', 'player', 'loadout'].includes(key)
        ? 'Battle' + key[0].toUpperCase() + key.slice(1)
        : key
export const artUrl = (item: Artwork, small = false) =>
    '/api/art?path=' + encodeURIComponent(item.path) + '&thumb=' + Number(small) + '&v=' + item.modified
export const isImage = (item: Artwork) => !['blend', 'fbx'].includes(item.format)
export const date = (time: number) =>
    new Intl.DateTimeFormat('ja-JP', { year: 'numeric', month: '2-digit', day: '2-digit' }).format(time)
export function matches(text: string, query: string) {
    const normalized = text.toLocaleLowerCase()
    return query
        .trim()
        .toLocaleLowerCase()
        .split(/\s+/)
        .every((word) => normalized.includes(word))
}
export function Modal({
    children,
    close,
    label,
    wide = false,
}: {
    children: ReactNode
    close: () => void
    label: string
    wide?: boolean
}) {
    const ref = useRef<HTMLDialogElement>(null)
    useEffect(() => {
        const dialog = ref.current!
        dialog.showModal()
        return () => dialog.close()
    }, [])
    return (
        <dialog
            ref={ref}
            aria-label={label}
            className={wide ? 'wide' : ''}
            onCancel={(e) => {
                e.preventDefault()
                close()
            }}
            onClick={(e) => {
                if (e.target === ref.current) close()
            }}
        >
            <div className="modal">{children}</div>
        </dialog>
    )
}
export function Filter({ value, set, placeholder }: { value: string; set: (q: string) => void; placeholder: string }) {
    return (
        <label className="filter">
            <Search size={17} />
            <input type="search" placeholder={placeholder} value={value} onChange={(e) => set(e.target.value)} />
        </label>
    )
}
export function CopyPath({ path }: { path: string }) {
    const [copied, set] = useState(false)
    return (
        <button
            className="icon"
            title={copied ? 'コピーしました' : 'パスをコピー'}
            onClick={async () => {
                await navigator.clipboard.writeText(path)
                set(true)
                setTimeout(() => set(false), 1400)
            }}
        >
            {copied ? <Check /> : <Copy />}
        </button>
    )
}
export function DocIcon({ page }: { page: Page }) {
    const Icon = area(page.path) === 'notes' ? StickyNote : FileText
    return <Icon size={17} className={'ink ' + area(page.path)} />
}
export function SearchAll({ data, close }: { data: Catalog; close: () => void }) {
    const [query, set] = useState('')
    const results = [
        ...data.tables.map((t) => ({
            name: tableName(t.key) + ' · ' + t.title,
            sub: t.path,
            link: '#master/' + t.key,
            text: JSON.stringify(t.rows),
            icon: Database,
        })),
        ...data.stories.map((s) => ({
            name: s.title,
            sub: s.path,
            link: '#docs/' + s.path,
            text: s.status,
            icon: Columns3,
        })),
        ...docs(data).map((p) => ({
            name: p.title,
            sub: p.path,
            link: '#docs/' + p.path,
            text: p.body,
            icon: FileText,
        })),
        ...assets(data).map((a) => ({
            name: filename(a.path),
            sub: a.path,
            link: '#art/' + a.path,
            text: categoryNames[a.category] || '',
            icon: Image,
        })),
    ]
    const filtered = results
        .filter((r) => matches([r.name, r.sub, r.text].join(' '), query))
        .sort((a, b) => Number(matches(b.name, query)) - Number(matches(a.name, query)))
    return (
        <Modal close={close} label="横断検索">
            <div
                className="row searchTitle"
                onKeyDown={(e) => {
                    if (e.key === 'Enter' && !e.nativeEvent.isComposing && filtered.length) {
                        location.hash = filtered[0].link
                        close()
                    }
                }}
            >
                <Filter value={query} set={set} placeholder="文書の本文、素材名、マスター、PBI を検索" />
                <button className="icon" title="閉じる" onClick={close}>
                    <X />
                </button>
            </div>
            <div className="results">
                {filtered.map((r) => (
                    <a key={r.link} href={r.link} onClick={close}>
                        <r.icon />
                        <div>
                            <strong>{r.name}</strong>
                            <small>{r.sub}</small>
                        </div>
                    </a>
                ))}
                {!filtered.length && <p className="empty">一致する項目はありません</p>}
            </div>
        </Modal>
    )
}
