import { Fragment, useEffect, useRef, useState, type RefObject } from 'react'
import { ChevronRight, ExternalLink, File, Folder, Plus, Save, Trash2, X } from 'lucide-react'
import {
    assetCategories,
    assetColumns,
    assetStatuses,
    deliverableKinds,
    registryFile,
    type AssetDeliverable,
    type AssetEntry,
    type AssetRegistry as Registry,
} from '../shared/assetRegistry'
import type { Artwork, Catalog } from '../shared/model'
import { OpenFolder, Preview } from './Gallery'
import { CopyPath, Filter, matches, Modal } from './ui'

const rules = registryFile.replace('asset-registry.json', 'asset-list.md')
const widthsKey = 'sample-game.asset-registry.column-widths'

function GrowingCell({
    label,
    value,
    disabled,
    multiline = false,
    change,
}: {
    label: string
    value: string
    disabled: boolean
    multiline?: boolean
    change: (value: string) => void
}) {
    return (
        <div className="registry-growing-cell" data-value={value}>
            <textarea
                aria-label={label}
                rows={1}
                disabled={disabled}
                value={value}
                onChange={(event) =>
                    change(multiline ? event.target.value : event.target.value.replace(/[\r\n]+/g, ' '))
                }
            />
        </div>
    )
}

function ColumnHandle({ label, width, change }: { label: string; width: number; change: (width: number) => void }) {
    const drag = useRef<{ x: number; width: number } | undefined>(undefined)
    return (
        <span
            className="registry-column-handle"
            role="separator"
            tabIndex={0}
            aria-orientation="vertical"
            aria-label={label + 'の列幅'}
            aria-valuemin={64}
            aria-valuemax={1000}
            aria-valuenow={width}
            onPointerDown={(event) => {
                if (event.button !== 0) return
                event.preventDefault()
                event.currentTarget.setPointerCapture(event.pointerId)
                drag.current = { x: event.clientX, width }
            }}
            onPointerMove={(event) => {
                if (drag.current) change(drag.current.width + event.clientX - drag.current.x)
            }}
            onLostPointerCapture={() => {
                drag.current = undefined
            }}
            onKeyDown={(event) => {
                if (event.key === 'ArrowLeft' || event.key === 'ArrowRight') {
                    event.preventDefault()
                    change(width + (event.key === 'ArrowLeft' ? -12 : 12))
                }
            }}
        />
    )
}

interface FolderListing {
    path: string
    parent: string | null
    folders: { name: string; path: string }[]
    files: string[]
}

type BrowserDirectory = FileSystemDirectoryHandle & {
    queryPermission(options: { mode: 'read' }): Promise<PermissionState>
    requestPermission(options: { mode: 'read' }): Promise<PermissionState>
}
type DirectoryPicker = (options: { id: string; startIn?: FileSystemDirectoryHandle }) => Promise<BrowserDirectory>
let projectFolder: BrowserDirectory | undefined
const projectFolderStorage = new Promise<IDBDatabase>((resolve, reject) => {
    const request = indexedDB.open('sample-game-folder-picker', 1)
    request.onupgradeneeded = () => request.result.createObjectStore('folders')
    request.onsuccess = () => resolve(request.result)
    request.onerror = () => reject(request.error)
}).catch(() => undefined)

void projectFolderStorage.then((database) => {
    if (!database || projectFolder) return
    const request = database.transaction('folders').objectStore('folders').get('project')
    request.onsuccess = () => {
        projectFolder ??= request.result as BrowserDirectory | undefined
    }
})

async function rememberProject(folder: BrowserDirectory) {
    projectFolder = folder
    const database = await projectFolderStorage
    if (database) database.transaction('folders', 'readwrite').objectStore('folders').put(folder, 'project')
}

async function initialFolder(root: FileSystemDirectoryHandle, item: AssetDeliverable) {
    const prefix = item.kind === 'unity' ? 'Assets/' : 'art-source/sample-game/'
    const parts = item.path.split('/')
    if (!item.path.startsWith(prefix) || parts.some((part) => !part || part === '.' || part === '..')) return root
    let folder = root
    for (const [index, part] of parts.entries()) {
        const child = await folder.getDirectoryHandle(part).catch(() => undefined)
        if (child) folder = child
        else if (index === parts.length - 1 && (await folder.getFileHandle(part).catch(() => undefined))) return folder
        else return root
    }
    return folder
}

function AssetLinks({ items, data }: { items: AssetDeliverable[]; data: Catalog }) {
    const [preview, setPreview] = useState<{ item: Artwork; files: Artwork[] }>()
    const [loadingPath, setLoadingPath] = useState('')
    const [previewError, setPreviewError] = useState('')
    const previewFormats = ['png', 'jpg', 'jpeg', 'gif', 'webp', 'tga', 'fbx']
    async function openPreview(path: string, fallback: Artwork[]) {
        setPreviewError('')
        if (fallback.length) {
            setPreview({ item: fallback[0], files: fallback })
            return
        }
        setLoadingPath(path)
        try {
            const result = await fetch('/api/asset-list/previews?path=' + encodeURIComponent(path))
            const files: Artwork[] = result.ok ? await result.json() : []
            if (!files.length) setPreviewError('このフォルダにプレビュー対応ファイルが見つかりません。')
            else setPreview({ item: files[0], files })
        } catch {
            setPreviewError('フォルダのプレビューを読み込めませんでした。')
        } finally {
            setLoadingPath('')
        }
    }
    if (!items.length) return <small>成果物未登録</small>
    return (
        <>
            <ul className="asset-registry-links">
                {items.map((item, index) => {
                    const format = item.path.split('.').at(-1)?.toLowerCase() ?? ''
                    const compatible = previewFormats.includes(format)
                    const files = compatible
                        ? [
                              data.art.find((art) => art.path === item.path) ?? {
                                  path: item.path,
                                  format,
                                  category: '',
                                  bytes: 0,
                                  modified: 0,
                              },
                          ]
                        : data.art
                              .filter(
                                  (art) =>
                                      art.path.startsWith(item.path.replace(/\/$/, '') + '/') &&
                                      previewFormats.includes(art.format),
                              )
                              .sort(
                                  (a, b) =>
                                      Number(a.format === 'tga') - Number(b.format === 'tga') ||
                                      a.path.localeCompare(b.path),
                              )
                    return (
                        <li key={index}>
                            <div>
                                {files.length || !item.path.split('/').at(-1)?.includes('.') ? (
                                    <button
                                        className="asset-preview-link"
                                        type="button"
                                        title="プレビュー"
                                        disabled={!!loadingPath}
                                        onClick={() => void openPreview(item.path, files)}
                                    >
                                        {item.label} <ExternalLink size={13} />{' '}
                                        {loadingPath === item.path && '読み込み中…'}
                                    </button>
                                ) : (
                                    <strong>{item.label}</strong>
                                )}
                                <small title={item.path}>
                                    {deliverableKinds[item.kind]} · {item.path}
                                </small>
                                {item.note && <small>{item.note}</small>}
                            </div>
                            <OpenFolder path={item.path} />
                            <CopyPath path={item.path} />
                        </li>
                    )
                })}
            </ul>
            {previewError && <small role="alert">{previewError}</small>}
            {preview && (
                <Preview
                    item={preview.item}
                    items={preview.files}
                    textures={[...data.art, ...preview.files]}
                    onClose={() => setPreview(undefined)}
                    onSelect={(item) => setPreview({ ...preview, item })}
                />
            )}
        </>
    )
}

function DeliverableEditor({
    entry,
    data,
    disabled,
    update,
}: {
    entry: AssetEntry
    data: Catalog
    disabled: boolean
    update: (assets: AssetDeliverable[]) => void
}) {
    const [picking, setPicking] = useState<number>()
    const [pickerError, setPickerError] = useState('')
    const [listing, setListing] = useState<FolderListing>()
    const [loadingFolder, setLoadingFolder] = useState(false)
    const [nativePicking, setNativePicking] = useState<number>()
    const [nativeError, setNativeError] = useState('')
    function change(index: number, patch: Partial<AssetDeliverable>) {
        update(entry.assets.map((item, position) => (position === index ? { ...item, ...patch } : item)))
    }
    async function pickNative(index: number, item: AssetDeliverable) {
        const browser = window as Window & { showDirectoryPicker?: DirectoryPicker }
        if (!browser.showDirectoryPicker) {
            await pick(index, item)
            return
        }
        setNativePicking(index)
        setNativeError('')
        try {
            if (!projectFolder) {
                const root = await browser.showDirectoryPicker({ id: 'sample-game-root' })
                const settings = await root.getDirectoryHandle('ProjectSettings').catch(() => undefined)
                if (!(await settings?.getFileHandle('ProjectVersion.txt').catch(() => undefined))) {
                    setNativeError('最初に game-framework フォルダを選択してください。')
                    return
                }
                await rememberProject(root)
                setNativeError('プロジェクトを設定しました。もう一度ボタンを押すと、現在の成果物フォルダが開きます。')
                return
            }
            const root = projectFolder
            if (
                (await root.queryPermission({ mode: 'read' })) !== 'granted' &&
                (await root.requestPermission({ mode: 'read' })) !== 'granted'
            ) {
                projectFolder = undefined
                setNativeError('プロジェクトへのアクセスが許可されていません。もう一度ボタンを押して選択してください。')
                return
            }
            const folder = await browser.showDirectoryPicker({
                id: 'sample-game-artifact',
                startIn: await initialFolder(root, item),
            })
            const path = (await root.resolve(folder))?.join('/') ?? ''
            const prefix = item.kind === 'unity' ? 'Assets/' : 'art-source/sample-game/'
            if (!path.startsWith(prefix))
                setNativeError('成果物の種類に合うプロジェクト内のフォルダを選択してください。')
            else change(index, { path })
        } catch (error) {
            if (!(error instanceof DOMException && error.name === 'AbortError')) {
                setNativeError('OSのフォルダ選択画面を開けませんでした。')
            }
        } finally {
            setNativePicking(undefined)
        }
    }

    async function pick(index: number, item: AssetDeliverable, path = item.path) {
        setPicking(index)
        setLoadingFolder(true)
        setPickerError('')
        try {
            const query = new URLSearchParams({ unity: item.kind === 'unity' ? '1' : '0', path })
            const response = await fetch('/api/asset-list/folders?' + query, { cache: 'no-store' })
            const result = await response.json()
            if (!response.ok) setPickerError(result.message)
            else setListing(result)
        } catch {
            setPickerError('フォルダを読み込めませんでした。')
        } finally {
            setLoadingFolder(false)
        }
    }
    function closePicker() {
        if (!loadingFolder) {
            setPicking(undefined)
            setListing(undefined)
        }
    }
    return (
        <div className="asset-deliverable-editor">
            <AssetLinks items={entry.assets.filter((item) => item.path && item.label)} data={data} />
            {entry.assets.map((item, index) => (
                <div className="asset-deliverable-row" key={index}>
                    <select
                        aria-label={'成果物 ' + (index + 1) + ' の種類'}
                        disabled={disabled}
                        value={item.kind}
                        onChange={(event) => change(index, { kind: event.target.value as AssetDeliverable['kind'] })}
                    >
                        {Object.entries(deliverableKinds).map(([key, label]) => (
                            <option key={key} value={key}>
                                {label}
                            </option>
                        ))}
                    </select>
                    <input
                        aria-label={'成果物 ' + (index + 1) + ' の呼び名'}
                        placeholder="呼び名"
                        disabled={disabled}
                        value={item.label}
                        onChange={(event) => change(index, { label: event.target.value })}
                    />
                    <div className="asset-path-control">
                        <input
                            aria-label={'成果物 ' + (index + 1) + ' のパス'}
                            autoComplete="off"
                            spellCheck={false}
                            placeholder={item.kind === 'unity' ? 'Assets/…' : 'art-source/sample-game/…'}
                            disabled={disabled}
                            value={item.path}
                            onChange={(event) => change(index, { path: event.target.value })}
                        />
                        <button
                            className="icon"
                            type="button"
                            title="OSのフォルダを選択（初回は game-framework を指定）"
                            aria-label={'成果物 ' + (index + 1) + ' のフォルダを選択'}
                            disabled={disabled || picking !== undefined || nativePicking !== undefined}
                            onClick={() => void pickNative(index, item)}
                        >
                            <Folder size={16} />
                        </button>
                        {nativeError && (
                            <button
                                className="btn"
                                type="button"
                                disabled={disabled || nativePicking !== undefined}
                                onClick={() => void pick(index, item)}
                            >
                                ポータル内で選択
                            </button>
                        )}
                    </div>
                    <input
                        aria-label={'成果物 ' + (index + 1) + ' の補足'}
                        placeholder="補足"
                        disabled={disabled}
                        value={item.note}
                        onChange={(event) => change(index, { note: event.target.value })}
                    />
                    <button
                        className="icon"
                        type="button"
                        title="リンクを削除"
                        aria-label={'成果物 ' + (index + 1) + ' のリンクを削除'}
                        disabled={disabled}
                        onClick={() => update(entry.assets.filter((_, position) => position !== index))}
                    >
                        <X />
                    </button>
                </div>
            ))}
            {nativePicking !== undefined && <small role="status">OSのフォルダ選択を待っています…</small>}
            {nativeError && <small role="alert">{nativeError}</small>}
            {picking !== undefined && (
                <Modal label="成果物フォルダを選択" close={closePicker}>
                    <header>
                        <h2>成果物フォルダを選択</h2>
                        <button className="icon" title="閉じる" disabled={loadingFolder} onClick={closePicker}>
                            <X />
                        </button>
                    </header>
                    <div className="toolbar">
                        <small title={listing?.path}>{listing?.path ?? '読み込み中…'}</small>
                        {listing?.parent && (
                            <button
                                className="btn"
                                disabled={loadingFolder}
                                onClick={() => void pick(picking, entry.assets[picking], listing.parent!)}
                            >
                                上のフォルダ
                            </button>
                        )}
                    </div>
                    {pickerError && (
                        <p className="error" role="alert">
                            {pickerError}
                        </p>
                    )}
                    <div className="folder-choices">
                        {listing?.folders.map((folder) => (
                            <button
                                className="tree-folder"
                                key={folder.path}
                                disabled={loadingFolder}
                                onClick={() => void pick(picking, entry.assets[picking], folder.path)}
                            >
                                <Folder size={16} />
                                {folder.name}
                            </button>
                        ))}
                        {listing?.files.map((name) => (
                            <div className="folder-file" key={name}>
                                <File size={16} />
                                {name}
                            </div>
                        ))}
                        {listing && !listing.folders.length && !listing.files.length && (
                            <p className="asset-registry-empty">このフォルダは空です</p>
                        )}
                    </div>
                    <div className="toolbar">
                        <span className="spacer" />
                        <button className="btn" disabled={loadingFolder} onClick={closePicker}>
                            キャンセル
                        </button>
                        <button
                            className="btn primary"
                            disabled={!listing?.parent || loadingFolder || !!pickerError}
                            onClick={() => {
                                if (!listing) return
                                change(picking, { path: listing.path })
                                closePicker()
                            }}
                        >
                            このフォルダを選択
                        </button>
                    </div>
                </Modal>
            )}
            <button
                className="btn"
                type="button"
                disabled={disabled}
                onClick={() => update([...entry.assets, { kind: 'source', label: '', path: '', note: '' }])}
            >
                <Plus />
                成果物を追加
            </button>
        </div>
    )
}

export function AssetRegistry({
    data,
    path,
    busy,
    dirty,
}: {
    data: Catalog
    path: string
    busy: RefObject<boolean>
    dirty: RefObject<boolean>
}) {
    const [registry, setRegistry] = useState<Registry>()
    const [error, setError] = useState('')
    const [query, setQuery] = useState('')
    const [categoryQuery, setCategoryQuery] = useState('')
    const [status, setStatus] = useState('')
    const [drafts, setDrafts] = useState<Record<string, AssetEntry>>({})
    const [removals, setRemovals] = useState<string[]>([])
    const [created, setCreated] = useState<AssetEntry>()
    const [expanded, setExpanded] = useState<string[]>([])
    const [saving, setSaving] = useState(false)
    const [saved, setSaved] = useState(false)
    const [categoryPath, entryPath] = path.split('/')
    const category = (
        Object.hasOwn(assetCategories, categoryPath) ? categoryPath : 'character'
    ) as AssetEntry['category']
    const columns = Object.entries(assetColumns[category])
    const [widths, setWidths] = useState<Record<string, Record<string, number>>>(() => {
        try {
            return JSON.parse(localStorage.getItem(widthsKey) || '{}') ?? {}
        } catch {
            return {}
        }
    })
    const standardColumns = [
        { key: 'id', label: 'ID', width: 92 },
        { key: 'name', label: '呼び名', width: 190 },
        ...columns.map(([key, label]) => ({ key: 'detail:' + key, label, width: 190 })),
        { key: 'description', label: '制作内容', width: 340 },
        { key: 'status', label: '状態', width: 135 },
        { key: 'assets', label: '成果物', width: 112 },
        { key: 'actions', label: '操作', width: 136 },
    ]
    const categoryWidths = widths[category] ?? {}
    const tableColumns = standardColumns.map((column) => ({
        ...column,
        width: Number.isFinite(categoryWidths[column.key]) ? categoryWidths[column.key] : column.width,
    }))
    function resizeColumn(key: string, width: number) {
        setWidths((previous) => ({
            ...previous,
            [category]: { ...previous[category], [key]: Math.max(64, Math.min(1000, Math.round(width))) },
        }))
    }
    useEffect(() => {
        try {
            localStorage.setItem(widthsKey, JSON.stringify(widths))
        } catch {
            /* このタブの表示設定は継続して利用できる。 */
        }
    }, [widths])

    useEffect(() => {
        let active = true
        async function load() {
            try {
                const response = await fetch('/api/asset-list', { cache: 'no-store' })
                if (!response.ok) throw new Error()
                const result: Registry = await response.json()
                if (active) setRegistry(result)
            } catch {
                if (active) setError('アセットリストを読み込めませんでした。')
            }
        }
        void load()
        return () => {
            active = false
        }
    }, [data])
    useEffect(() => {
        setDrafts({})
        setRemovals([])
        setCreated(undefined)
        setExpanded(entryPath ? [entryPath] : [])
        setError('')
        setSaved(false)
        setStatus('')
        setQuery('')
    }, [path, data, entryPath])

    const originals = registry?.records.filter((item) => item.category === category) ?? []
    const rows = originals
        .filter(
            (item) =>
                (!status || item.status === status) &&
                matches(
                    [
                        item.id,
                        item.name,
                        item.description,
                        ...Object.values(item.details ?? {}),
                        ...item.assets.map((asset) => asset.path),
                    ].join(' '),
                    query,
                ),
        )
        .sort((a, b) => a.id.localeCompare(b.id))

    function update(original: AssetEntry, patch: Partial<AssetEntry>) {
        const next = { ...drafts, [original.id]: { ...original, ...drafts[original.id], ...patch } }
        if (JSON.stringify(next[original.id]) === JSON.stringify(original)) delete next[original.id]
        setDrafts(next)
        dirty.current = Object.keys(next).length > 0 || !!created || !!removals.length
        setSaved(false)
        setError('')
    }
    function addRow() {
        setCreated({ category, id: '', name: '', description: '', status: 'pending', assets: [] })
        setExpanded([...expanded, 'new'])
        setError('')
        setSaved(false)
        dirty.current = true
    }
    async function save() {
        if (!registry || busy.current) return
        busy.current = true
        setSaving(true)
        setError('')
        try {
            const response = await fetch('/api/asset-list', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
                    entries: created
                        ? [created]
                        : Object.values(drafts).filter((entry) => !removals.includes(entry.id)),
                    removals: created ? [] : removals.map((id) => category + '/' + id),
                    create: !!created,
                    revision: registry.revision,
                }),
            })
            const result = await response.json()
            if (!response.ok) {
                setError(result.message)
                return
            }
            setRegistry(result)
            if (created) {
                setExpanded(expanded.map((id) => (id === 'new' ? created.id : id)))
                setCreated(undefined)
                dirty.current = Object.keys(drafts).length > 0 || removals.length > 0
            } else {
                setDrafts({})
                setRemovals([])
                dirty.current = false
            }
            setSaved(true)
        } catch {
            setError('保存を確認できません。アセットリストの状態を確認してください。')
        } finally {
            busy.current = false
            setSaving(false)
        }
    }
    function renderRow(original: AssetEntry, isNew = false) {
        const id = isNew ? 'new' : original.id
        const item = isNew ? original : (drafts[id] ?? original)
        const open = expanded.includes(id)
        const removed = !isNew && removals.includes(id)
        const disabled = saving || removed
        const change = (patch: Partial<AssetEntry>) => {
            if (isNew) {
                setCreated({ ...item, ...patch })
                setError('')
            } else update(original, patch)
        }
        const label = isNew ? '新規' : id
        return (
            <Fragment key={id}>
                <tr className={removed ? 'registry-removed' : isNew || drafts[id] ? 'registry-changed' : undefined}>
                    <td>
                        {isNew ? (
                            <input
                                aria-label="新しいID"
                                autoComplete="off"
                                placeholder="4桁のID"
                                inputMode="numeric"
                                maxLength={4}
                                disabled={disabled}
                                value={item.id}
                                onChange={(event) => change({ id: event.target.value })}
                            />
                        ) : (
                            <strong>{id}</strong>
                        )}
                    </td>
                    <td>
                        <GrowingCell
                            label={label + ' 呼び名'}
                            disabled={disabled}
                            value={item.name}
                            change={(value) => change({ name: value })}
                        />
                    </td>
                    {columns.map(([key, title]) => (
                        <td key={key}>
                            <GrowingCell
                                label={label + ' ' + title}
                                disabled={disabled}
                                value={item.details?.[key] ?? ''}
                                change={(value) => change({ details: { ...item.details, [key]: value } })}
                            />
                        </td>
                    ))}
                    <td>
                        <GrowingCell
                            label={label + ' 制作内容'}
                            multiline
                            disabled={disabled}
                            value={item.description}
                            change={(value) => change({ description: value })}
                        />
                    </td>
                    <td>
                        <select
                            aria-label={label + ' 状態'}
                            disabled={disabled}
                            value={item.status}
                            onChange={(event) => change({ status: event.target.value as AssetEntry['status'] })}
                        >
                            {Object.entries(assetStatuses).map(([key, title]) => (
                                <option key={key} value={key}>
                                    {title}
                                </option>
                            ))}
                        </select>
                    </td>
                    <td>
                        <button
                            className="btn"
                            aria-label={label + ' の成果物'}
                            aria-expanded={open}
                            onClick={() =>
                                setExpanded(open ? expanded.filter((value) => value !== id) : [...expanded, id])
                            }
                        >
                            <ChevronRight size={15} /> {item.assets.length} 件
                        </button>
                    </td>
                    <td>
                        {removed ? (
                            <button
                                className="btn"
                                disabled={saving}
                                onClick={() => {
                                    const next = removals.filter((value) => value !== id)
                                    setRemovals(next)
                                    dirty.current = !!(next.length || Object.keys(drafts).length || created)
                                    setError('')
                                }}
                            >
                                削除を取り消す
                            </button>
                        ) : (
                            <button
                                className="icon"
                                disabled={saving}
                                title={isNew ? '追加を取り消す' : '行を削除'}
                                aria-label={isNew ? '追加を取り消す' : id + ' を削除'}
                                onClick={() => {
                                    if (isNew) {
                                        setCreated(undefined)
                                        dirty.current = !!(Object.keys(drafts).length || removals.length)
                                    } else if (
                                        confirm(id + '「' + item.name + '」を削除予定にしますか？ ファイルは残ります。')
                                    ) {
                                        setRemovals([...removals, id])
                                        dirty.current = true
                                    }
                                    setSaved(false)
                                    setError('')
                                }}
                            >
                                <Trash2 size={16} />
                            </button>
                        )}
                    </td>
                </tr>
                {open && !removed && (
                    <tr>
                        <td className="asset-detailed-cell" colSpan={6 + columns.length}>
                            <DeliverableEditor
                                entry={item}
                                data={data}
                                disabled={disabled}
                                update={(assets) => change({ assets })}
                            />
                        </td>
                    </tr>
                )}
            </Fragment>
        )
    }

    return (
        <div className="master-workspace">
            <section className="panel library master-library" aria-label="アセット種別">
                <Filter value={categoryQuery} set={setCategoryQuery} placeholder="種別を検索" />
                <div>
                    {Object.entries(assetCategories)
                        .filter(([key, label]) => matches(key + ' ' + label, categoryQuery))
                        .map(([key, label]) => (
                            <a
                                key={key}
                                href={'#asset-list/' + key}
                                className={key === category ? 'current' : undefined}
                                aria-current={key === category ? 'page' : undefined}
                            >
                                <Folder size={16} />
                                <div>
                                    <strong>{label}</strong>
                                </div>
                                <span className="master-row-count">
                                    {registry?.records.filter((item) => item.category === key).length ?? 0} 件
                                </span>
                            </a>
                        ))}
                </div>
            </section>
            <div className="master-content">
                <div className="heading">
                    <h1>{assetCategories[category]}のアセット一覧</h1>
                    <a className="btn" href={'#docs/' + rules}>
                        登録ルール
                    </a>
                    <button className="btn" disabled={!registry || saving || !!created} onClick={addRow}>
                        <Plus />
                        行を追加
                    </button>
                    <button
                        className="btn primary"
                        disabled={!registry || saving || (!created && !Object.keys(drafts).length && !removals.length)}
                        onClick={save}
                    >
                        <Save />
                        {saving ? '保存中…' : created ? '追加行を保存' : '変更を保存'}
                    </button>
                </div>
                {error && (
                    <p role="alert" className="error">
                        {error}
                    </p>
                )}
                {saved && (
                    <p className="asset-registry-empty" role="status">
                        保存しました
                    </p>
                )}
                {!registry ? (
                    !error && <p className="empty">読み込み中…</p>
                ) : (
                    <section className="panel record-list asset-inline-editor">
                        <div className="toolbar asset-registry-filters">
                            <Filter value={query} set={setQuery} placeholder="ID・呼び名・パスを検索" />
                            <select
                                aria-label="状態で絞り込み"
                                value={status}
                                onChange={(event) => setStatus(event.target.value)}
                            >
                                <option value="">すべての状態</option>
                                {Object.entries(assetStatuses).map(([key, title]) => (
                                    <option key={key} value={key}>
                                        {title}
                                    </option>
                                ))}
                            </select>
                            <small>
                                {rows.length} / {originals.length} 件
                            </small>
                            {!!(created || Object.keys(drafts).length || removals.length) && (
                                <button
                                    className="btn"
                                    disabled={saving}
                                    onClick={() => {
                                        setCreated(undefined)
                                        setDrafts({})
                                        setRemovals([])
                                        setError('')
                                        dirty.current = false
                                    }}
                                >
                                    変更を取り消す
                                </button>
                            )}
                        </div>
                        <div className="asset-grid-scroll">
                            <table style={{ width: tableColumns.reduce((sum, column) => sum + column.width, 0) }}>
                                <colgroup>
                                    {tableColumns.map((column) => (
                                        <col key={column.key} style={{ width: column.width }} />
                                    ))}
                                </colgroup>
                                <thead>
                                    <tr>
                                        {tableColumns.map((column) => (
                                            <th scope="col" key={column.key}>
                                                {column.label}
                                                <ColumnHandle
                                                    label={column.label}
                                                    width={column.width}
                                                    change={(width) => resizeColumn(column.key, width)}
                                                />
                                            </th>
                                        ))}
                                    </tr>
                                </thead>
                                <tbody>
                                    {rows.map((item) => renderRow(item))}
                                    {created && renderRow(created, true)}
                                </tbody>
                            </table>
                        </div>
                        {!rows.length && !created && <p className="empty">表示するアセットがありません。</p>}
                    </section>
                )}
            </div>
        </div>
    )
}
