import { lazy, Suspense, useEffect, useState } from 'react'
import { Box, ChevronLeft, ChevronRight, X, ZoomIn, ZoomOut, ImageOff, FolderOpen } from 'lucide-react'
import type { Catalog, Artwork } from '../shared/model'
import { assets, categoryNames, artUrl, filename, isImage, CopyPath, Modal, Filter, matches } from './ui'

const Model = lazy(() => import('./Model'))

function Picture({ item, small = false, textures = [] }: { item: Artwork; small?: boolean; textures?: Artwork[] }) {
    const [error, set] = useState(false)
    const [ready, loaded] = useState(false)
    if (!small && item.format === 'fbx')
        return (
            <Suspense fallback="読み込み中…">
                <Model item={item} textures={textures} />
            </Suspense>
        )
    if (!isImage(item))
        return (
            <span className="file">
                <Box />
                {item.format.toUpperCase()}
            </span>
        )
    if (error)
        return (
            <span className="file">
                <ImageOff />
                プレビューを取得できません
            </span>
        )
    return (
        <>
            {!ready && <span className="placeholder">読み込み中…</span>}
            <img
                onLoad={() => loaded(true)}
                loading={small ? 'lazy' : 'eager'}
                src={artUrl(item, small)}
                alt={filename(item.path)}
                onError={() => set(true)}
            />
        </>
    )
}

export function OpenFolder({ path }: { path: string }) {
    const [opening, setOpening] = useState(false)
    const [error, setError] = useState('')
    async function open() {
        setOpening(true)
        setError('')
        try {
            const response = await fetch('/api/art/open-folder', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ path }),
            })
            if (!response.ok) throw new Error()
        } catch {
            setError('フォルダを開けませんでした。')
        } finally {
            setOpening(false)
        }
    }
    return (
        <>
            {error && <small role="alert">{error}</small>}
            <button
                className="icon"
                title="保存先フォルダを開く"
                aria-label="保存先フォルダを開く"
                disabled={opening}
                onClick={open}
            >
                <FolderOpen />
            </button>
        </>
    )
}

export function Preview({
    item,
    items,
    textures,
    onClose,
    onSelect,
}: {
    item: Artwork
    items: Artwork[]
    textures: Artwork[]
    onClose?: () => void
    onSelect?: (item: Artwork) => void
}) {
    const [zoom, set] = useState(false)
    const close = () => {
        if (onClose) {
            onClose()
            return
        }
        location.replace('#art')
    }
    const step = (delta: number) => {
        if (items.length < 2) return
        const next = items[(items.indexOf(item) + items.length + delta) % items.length]
        if (onSelect) onSelect(next)
        else if (!onClose) location.replace('#art/' + next.path)
        set(false)
    }
    useEffect(() => {
        function key(e: KeyboardEvent) {
            if (e.key === 'ArrowLeft') step(-1)
            if (e.key === 'ArrowRight') step(1)
        }
        window.addEventListener('keydown', key)
        return () => window.removeEventListener('keydown', key)
    })
    return (
        <Modal label="アートプレビュー" close={close} wide>
            <div className="toolbar">
                <strong>{filename(item.path)}</strong>
                <span className="spacer" />
                {isImage(item) && (
                    <button className="icon" title="拡大・縮小" onClick={() => set(!zoom)}>
                        {zoom ? <ZoomOut /> : <ZoomIn />}
                    </button>
                )}
                <button title="閉じる" className="icon" onClick={close}>
                    <X />
                </button>
            </div>
            {onSelect && items.length > 1 && (
                <div className="toolbar">
                    <select
                        className="preview-file-select"
                        aria-label="プレビューするファイル"
                        value={item.path}
                        onChange={(event) => {
                            const next = items.find((file) => file.path === event.target.value)
                            if (next) {
                                set(false)
                                onSelect(next)
                            }
                        }}
                    >
                        {items.map((file) => (
                            <option key={file.path} value={file.path}>
                                {file.path}
                            </option>
                        ))}
                    </select>
                </div>
            )}
            <div className={'largeImage' + (zoom ? ' zoom' : '')}>
                <Picture key={item.path} item={item} textures={textures} />
            </div>
            <div className="toolbar">
                <small title={item.path}>
                    {item.path}
                    {item.bytes > 0 && '　' + (item.bytes / 1048576).toFixed(2) + ' MB'}
                </small>
                <OpenFolder key={item.path} path={item.path} />
                <CopyPath path={item.path} />
                {items.length > 1 && (
                    <>
                        <button title="前の素材" className="icon" onClick={() => step(-1)}>
                            <ChevronLeft />
                        </button>
                        <span>
                            {items.indexOf(item) + 1} / {items.length}
                        </span>
                        <button title="次の素材" className="icon" onClick={() => step(1)}>
                            <ChevronRight />
                        </button>
                    </>
                )}
            </div>
        </Modal>
    )
}
export function Gallery({ data, path }: { data: Catalog; path: string }) {
    const [query, set] = useState('')
    const [category, select] = useState('')
    const [format, setFormat] = useState('')
    const all = assets(data).sort(
        (a, b) =>
            Number(b.category === 'concept-art') - Number(a.category === 'concept-art') ||
            Number(isImage(b)) - Number(isImage(a)),
    )
    const filtered = all.filter(
        (a) => (!category || category === a.category) && (!format || format === a.format) && matches(a.path, query),
    )
    const current = data.art.find((a) => a.path === path)
    return (
        <>
            <div className="heading">
                <h1>
                    アートソース <small>{filtered.length} 点</small>
                </h1>
                <a className="btn" href="#asset-list">
                    アセットリスト
                </a>
                <Filter value={query} set={set} placeholder="ファイル名・ID を検索" />
                <select aria-label="種別" value={category} onChange={(e) => select(e.target.value)}>
                    <option value="">すべての種別</option>
                    {Array.from(new Set(all.map((a) => a.category))).map((k) => (
                        <option value={k} key={k}>
                            {categoryNames[k] || k}
                        </option>
                    ))}
                </select>
                <select aria-label="形式" value={format} onChange={(e) => setFormat(e.target.value)}>
                    <option value="">すべての形式</option>
                    {Array.from(new Set(all.map((a) => a.format))).map((k) => (
                        <option value={k} key={k}>
                            {k.toUpperCase()}
                        </option>
                    ))}
                </select>
            </div>
            <div className="gallery">
                {filtered.map((item) => (
                    <a className="panel" key={item.path} href={'#art/' + item.path} title={item.path}>
                        <div>
                            <Picture item={item} small />
                        </div>
                        <strong>{filename(item.path)}</strong>
                        <small>
                            {categoryNames[item.category] || item.category}{' '}
                            {item.path.split('/').slice(3, -1).join(' / ')}
                        </small>
                    </a>
                ))}
            </div>
            {!filtered.length && <div className="empty">条件に一致する素材はありません</div>}
            {current && (
                <Preview
                    textures={all.filter((asset) => isImage(asset))}
                    item={current}
                    items={filtered.includes(current) ? filtered : [current]}
                />
            )}
        </>
    )
}
