import { useEffect, useRef, useState, type DragEvent, type ClipboardEvent, type RefObject, type ReactNode } from 'react'
import { EditorView, keymap, lineNumbers, drawSelection } from '@codemirror/view'
import { defaultKeymap, history, historyKeymap } from '@codemirror/commands'
import { oneDark } from '@codemirror/theme-one-dark'
import { markdown } from '@codemirror/lang-markdown'
import { ImagePlus, Save, Columns2, X } from 'lucide-react'
import type { Catalog, Page } from '../shared/model'

interface Props {
    page: Page
    close: () => void
    saved: (data: Catalog) => void
    preview: (body: string, urls: Map<string, string>) => ReactNode
    dirty: RefObject<boolean>
    busy: RefObject<boolean>
}
const extensions: Record<string, string> = {
    'image/png': 'png',
    'image/jpeg': 'jpg',
    'image/webp': 'webp',
    'image/gif': 'gif',
}

function encode(file: File): Promise<string> {
    return new Promise((resolve, reject) => {
        const reader = new FileReader()
        reader.onload = () => resolve(String(reader.result).split(',')[1])
        reader.onerror = reject
        reader.readAsDataURL(file)
    })
}

export default function DocumentEditor({ page, close, saved, preview, dirty, busy }: Props) {
    const original = page.body.replace(/\r\n/g, '\n')
    const [body, setBody] = useState(original)
    const [error, fail] = useState('')
    const [saving, setSaving] = useState(false)
    const [split, toggle] = useState(true)
    const mount = useRef<HTMLDivElement>(null)
    const picker = useRef<HTMLInputElement>(null)
    const editor = useRef<EditorView | null>(null)
    const images = useRef(new Map<string, File>())
    const urls = useRef(new Map<string, string>())
    useEffect(() => {
        const view = new EditorView({
            doc: original,
            parent: mount.current!,
            extensions: [
                oneDark,
                markdown(),
                history(),
                lineNumbers(),
                drawSelection(),
                EditorView.lineWrapping,
                keymap.of([...defaultKeymap, ...historyKeymap]),
                EditorView.contentAttributes.of({ 'aria-label': 'Markdown 編集' }),
                EditorView.updateListener.of((update) => {
                    if (!update.docChanged) return
                    const value = update.state.doc.toString()
                    dirty.current = value !== original
                    setBody(value)
                }),
            ],
        })
        editor.current = view
        view.focus()
        return () => {
            view.destroy()
            for (const url of urls.current.values()) URL.revokeObjectURL(url)
        }
    }, [original, dirty])
    function insert(files: File[], position?: number) {
        const view = editor.current
        if (!view || !files.length || busy.current) return
        if (files.some((f) => !extensions[f.type] || f.size > 12 * 1024 * 1024)) {
            fail('PNG・JPEG・WebP・GIF 形式で、1 枚 12 MB 以内の画像を選択してください')
            return
        }
        fail('')
        const snippets = files.map((file) => {
            const path = 'img/' + crypto.randomUUID() + '.' + extensions[file.type]
            images.current.set(path, file)
            urls.current.set(path, URL.createObjectURL(file))
            const alt = file.name.replace(/\.[^.]+$/, '').replace(/[[\]\\\n\r]/g, '') || '画像'
            return '![' + alt + '](' + path + ')'
        })
        const { from, to } = view.state.selection.main
        const start = position ?? from
        const text = snippets.join('\n\n')
        view.dispatch({
            changes: { from: start, to: position ?? to, insert: text },
            selection: { anchor: start + text.length },
            scrollIntoView: true,
        })
        view.focus()
    }
    function paste(e: ClipboardEvent) {
        const files = Array.from(e.clipboardData.files)
        if (!files.length) return
        e.preventDefault()
        e.stopPropagation()
        insert(files)
    }
    function drop(e: DragEvent) {
        if (!e.dataTransfer.files.length) return
        e.preventDefault()
        e.stopPropagation()
        const position = editor.current?.posAtCoords({ x: e.clientX, y: e.clientY })
        insert(Array.from(e.dataTransfer.files), position ?? undefined)
    }
    async function save() {
        if (busy.current || !dirty.current) return
        const used = Array.from(images.current).filter(([path]) => body.includes('(' + path + ')'))
        if (used.reduce((sum, [, file]) => sum + file.size, 0) > 24 * 1024 * 1024) {
            fail('一度に保存できる画像は合計 24 MB までです')
            return
        }
        busy.current = true
        setSaving(true)
        fail('')
        try {
            const attachments = await Promise.all(
                used.map(async ([path, file]) => ({ path, data: await encode(file) })),
            )
            const response = await fetch('/api/document', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ path: page.path, revision: page.revision, body, attachments }),
            })
            const result = await response.json()
            if (!response.ok) {
                fail(result.message)
                return
            }
            dirty.current = false
            saved(result)
        } catch {
            fail('保存を確認できません。接続とファイルの状態を確認してください。')
        } finally {
            busy.current = false
            setSaving(false)
        }
    }
    function cancel() {
        if (dirty.current && !confirm('文書と画像の未保存の変更を破棄しますか？')) return
        dirty.current = false
        close()
    }
    return (
        <section
            className="panel writer"
            onDropCapture={drop}
            onPasteCapture={paste}
            onDragOverCapture={(e) => {
                if (e.dataTransfer.types.includes('Files')) e.preventDefault()
            }}
            onKeyDownCapture={(e) => {
                if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 's') {
                    e.preventDefault()
                    void save()
                }
            }}
        >
            <div className="toolbar">
                <strong title={page.path}>{page.title}</strong>
                {body !== original && <span className="pending">未保存</span>}
                <span className="spacer" />
                <input
                    ref={picker}
                    hidden
                    type="file"
                    multiple
                    accept="image/png,image/jpeg,image/webp,image/gif"
                    onChange={(e) => {
                        insert(Array.from(e.target.files || []))
                        e.target.value = ''
                    }}
                />
                <button disabled={saving} className="btn" title="画像を挿入" onClick={() => picker.current?.click()}>
                    <ImagePlus />
                    画像
                </button>
                <button
                    className={'icon ' + (split ? 'accent' : '')}
                    title="プレビューを切り替え"
                    aria-pressed={split}
                    onClick={() => toggle(!split)}
                >
                    <Columns2 />
                </button>
                <button disabled={saving} className="icon" title="編集を終了" onClick={cancel}>
                    <X />
                </button>
                <button disabled={saving || body === original} className="btn primary" onClick={save}>
                    <Save />
                    {saving ? '保存中…' : '保存'}
                </button>
            </div>
            <div className={'writing' + (split ? ' split' : '')}>
                <div className="code" ref={mount} inert={saving} />
                {split && preview(body, urls.current)}
            </div>
            {error ? (
                <p className="error" role="alert">
                    {error}
                </p>
            ) : (
                <small>画像は貼り付け・ドロップで挿入　 · 　Ctrl + S で保存</small>
            )}
        </section>
    )
}
