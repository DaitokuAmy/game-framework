import Fastify from 'fastify'
import serve from '@fastify/static'
import { fileURLToPath } from 'node:url'
import { dirname, extname, resolve, sep } from 'node:path'
import { readFile, realpath, mkdir, stat, readdir } from 'node:fs/promises'
import { execFile } from 'node:child_process'
import { promisify } from 'node:util'
import { createHash } from 'node:crypto'
import { saveDocument, type DocumentChange } from './documents.ts'
import { loadAssetRegistry, saveAssetEntry, validateAssetEntry } from './assetRegistry.ts'
import { listAssetFolders, openAssetFolder } from './folderPicker.ts'
import type { AssetEntry } from '../shared/assetRegistry.ts'
import { catalog } from './catalog.ts'
import { loadTables, checkEdits, applyEdits, prepareRows } from './tables.ts'
import type { Artwork, Edit, RowChanges } from '../shared/model.ts'

const base = fileURLToPath(new URL('..', import.meta.url))
const root = await realpath(resolve(base, '../../..'))
const cache = resolve(base, '.cache')
await mkdir(cache, { recursive: true })
const port = Number(process.env.PORT || 4173)
const host = '127.0.0.1'
const address = 'http://' + host + ':' + port
const app = Fastify({ bodyLimit: 32000 })
const allowedHosts = [host + ':' + port, 'localhost:' + port]
app.addHook('onRequest', async (req, reply) => {
    reply.header('X-Content-Type-Options', 'nosniff').header('X-Frame-Options', 'DENY')
    const origin = req.headers.origin
    if (
        !allowedHosts.includes(req.host) ||
        (origin && origin !== 'http://' + req.host) ||
        (req.method === 'POST' && !req.headers['content-type']?.startsWith('application/json'))
    ) {
        return reply.code(403).send({ message: 'ローカルのポータルから操作してください' })
    }
})
app.register(serve, { root: resolve(base, 'dist') })

let index = await catalog(root)
app.get('/api/index', async (_, reply) => {
    index = await catalog(root)
    return reply.header('Cache-Control', 'no-store').send(index)
})

const conversions = new Map<string, Promise<Buffer>>()
async function convert(source: string, stamp: number, small: boolean) {
    const id = createHash('sha256')
        .update(source + stamp + small)
        .digest('hex')
    const output = resolve(cache, id + '.webp')
    try {
        return await readFile(output)
    } catch (error) {
        if ((error as NodeJS.ErrnoException).code !== 'ENOENT') throw error
    }
    await promisify(execFile)('python', [resolve(base, 'server/preview.py'), source, output, small ? '560' : '4096'], {
        windowsHide: true,
        timeout: 30000,
    })
    return readFile(output)
}

const previewFormats = new Set(['png', 'jpg', 'jpeg', 'gif', 'webp', 'tga', 'fbx'])
function previewFormat(path: string) {
    return extname(path).slice(1).toLowerCase()
}
async function registeredArtifacts() {
    return (await loadAssetRegistry(root).catch(() => undefined))?.records.flatMap((record) => record.assets) ?? []
}

function isAssetPath(path: unknown): path is string {
    return (
        typeof path === 'string' &&
        !!path &&
        !path.includes('\\') &&
        !path.split('/').some((part) => !part || part === '.' || part === '..')
    )
}

async function isRegisteredArtifact(path: string) {
    return (await registeredArtifacts()).some((asset) => path === asset.path || path.startsWith(asset.path + '/'))
}

app.get<{ Querystring: { path: string } }>('/api/asset-list/previews', async (req, reply) => {
    const artifact = (await registeredArtifacts()).find((item) => item.path === req.query.path)
    if (!artifact) return reply.code(404).send()
    async function collect(path: string): Promise<Artwork[]> {
        const expected = resolve(root, path)
        const source = await realpath(expected).catch(() => '')
        if (source !== expected || !source.startsWith(root + sep)) return []
        const info = await stat(source)
        if (info.isDirectory()) {
            const entries = await readdir(source, { withFileTypes: true })
            const nested: Artwork[] = []
            for (const entry of entries) {
                if (entry.isDirectory() || (entry.isFile() && previewFormats.has(previewFormat(entry.name)))) {
                    nested.push(...(await collect(path + '/' + entry.name)))
                }
            }
            return nested
        }
        const format = previewFormat(path)
        return info.isFile() && previewFormats.has(format)
            ? [{ path, format, category: '', modified: info.mtimeMs, bytes: info.size }]
            : []
    }
    return (await collect(artifact.path)).sort((a, b) => a.path.localeCompare(b.path))
})

app.get<{ Querystring: { path: string; thumb?: string } }>('/api/art', async (req, reply) => {
    const indexed = index.art.find((entry) => entry.path === req.query.path)
    const path = req.query.path
    if (!isAssetPath(path) || (!indexed && !(await isRegisteredArtifact(path)))) {
        return reply.code(404).send()
    }
    const format = previewFormat(path)
    if (!previewFormats.has(format)) return reply.code(404).send()
    const expected = resolve(root, path)
    const source = await realpath(expected).catch(() => '')
    if (source !== expected || !source.startsWith(root + sep)) return reply.code(404).send()
    const info = await stat(source)
    if (!info.isFile()) return reply.code(404).send()
    const item = { path, format, modified: info.mtimeMs }
    if (item.format === 'fbx') return reply.type('application/octet-stream').send(await readFile(source))
    const small = req.query.thumb === '1'
    if (item.format === 'tga' || small) {
        const key = item.path + item.modified + small
        if (!conversions.has(key)) {
            conversions.set(
                key,
                convert(source, item.modified, small).finally(() => conversions.delete(key)),
            )
        }
        try {
            const image = await conversions.get(key)
            return reply.type('image/webp').send(image)
        } catch {
            if (item.format === 'tga') return reply.code(503).send({ message: 'Python と Pillow を確認してください' })
        }
    }
    return reply.type('image/' + (item.format === 'jpg' ? 'jpeg' : item.format)).send(await readFile(source))
})

app.post<{ Body: { path: string } }>('/api/art/open-folder', async (req, reply) => {
    const path = req.body?.path
    if (
        !isAssetPath(path) ||
        !(
            index.art.some((entry) => entry.path === path && path.startsWith('art-source/sample-game/')) ||
            (await isRegisteredArtifact(path))
        )
    ) {
        return reply.code(404).send({ message: '素材が見つかりません。' })
    }

    const expected = resolve(root, path)
    const source = await realpath(expected).catch(() => '')
    if (source !== expected || !source.startsWith(root + sep)) {
        return reply.code(404).send({ message: '素材の保存先を確認できません。' })
    }
    const folder = (await stat(source)).isDirectory() ? source : dirname(source)
    try {
        await openAssetFolder(folder)
        return reply.code(204).send()
    } catch {
        return reply.code(503).send({ message: 'フォルダを開けませんでした。' })
    }
})

app.get('/api/asset-list', async (_, reply) =>
    reply.header('Cache-Control', 'no-store').send(await loadAssetRegistry(root)),
)

let savingAssetEntry = false
app.get<{ Querystring: { unity?: string; path?: string } }>('/api/asset-list/folders', async (req, reply) => {
    const { unity, path } = req.query
    if ((unity !== '1' && unity !== '0') || typeof path !== 'string')
        return reply.code(400).send({ message: '選択条件が不正です。' })
    try {
        return await listAssetFolders(root, unity === '1', path)
    } catch {
        return reply.code(404).send({ message: 'フォルダを読み込めませんでした。' })
    }
})
app.post<{
    Body: { revision: string; entry?: AssetEntry; entries?: AssetEntry[]; create: boolean; removals?: string[] }
}>('/api/asset-list', async (req, reply) => {
    const { revision, entry, entries, create, removals = [] } = req.body ?? {}
    if (typeof revision !== 'string' || typeof create !== 'boolean')
        return reply.code(400).send({ message: '保存内容が不正です' })
    const updates = entries ?? (entry ? [entry] : [])
    if (
        !Array.isArray(updates) ||
        !Array.isArray(removals) ||
        removals.some((key) => typeof key !== 'string' || !/^[a-z-]+\/\d{4}$/.test(key)) ||
        (!updates.length && !removals.length) ||
        (create && (updates.length !== 1 || removals.length))
    ) {
        return reply.code(400).send({ message: '保存するアセットを確認してください' })
    }
    const invalid = updates.findIndex((item) => !item || validateAssetEntry(item))
    if (invalid >= 0)
        return reply
            .code(400)
            .send({ message: updates[invalid] ? validateAssetEntry(updates[invalid]!) : '保存内容が不正です' })
    if (savingAssetEntry) return reply.code(409).send({ message: '別の保存処理が進行中です' })
    savingAssetEntry = true
    try {
        const error = await saveAssetEntry(root, revision, updates, create, removals)
        if (error) return reply.code(409).send({ message: error })
        return await loadAssetRegistry(root)
    } finally {
        savingAssetEntry = false
    }
})

const writing = new Set<string>()
app.post<{ Body: DocumentChange }>('/api/document', { bodyLimit: 36 * 1024 * 1024 }, async (req, reply) => {
    const page = index.pages.find((p) => p.path === req.body?.path)
    if (!page) return reply.code(404).send({ message: '文書が見つかりません' })
    if (writing.has(page.path)) return reply.code(409).send({ message: 'この文書を保存中です' })
    writing.add(page.path)
    try {
        const issue = await saveDocument(root, page, req.body)
        if (issue) return reply.code(409).send({ message: issue })
        index = await catalog(root)
        return index
    } catch (error) {
        console.error(error)
        return reply.code(500).send({ message: '保存を確認できません。ファイルの状態を確認してください' })
    } finally {
        writing.delete(page.path)
    }
})

let saving = false
app.post<{ Body: { key: string; revision: string; edits: Edit[]; changes?: RowChanges } }>(
    '/api/table',
    async (req, reply) => {
        const { key, revision, edits, changes } = req.body ?? {}
        if (saving) return reply.code(409).send({ message: '別の保存処理が進行中です' })
        if (!Array.isArray(edits) || (!edits.length && !changes))
            return reply.code(400).send({ message: '変更を選択してください' })
        saving = true
        try {
            const tables = await loadTables(root)
            const table = tables.find((t) => t.key === key)
            if (!table || revision !== table.revision)
                return reply.code(409).send({ message: 'ファイルが更新されました。再読み込みしてください' })
            let draft = table
            if (changes) {
                if (!table.path.endsWith('.gftable'))
                    return reply.code(400).send({ message: '行の操作には .gftable が必要です' })
                try {
                    draft = prepareRows(table, changes, tables)
                } catch (error) {
                    return reply.code(400).send({ message: (error as Error).message })
                }
            }
            const issue = checkEdits(tables, draft, edits)
            if (issue) return reply.code(400).send({ message: issue })
            const error = await applyEdits(root, table, edits, changes)
            if (error) return reply.code(409).send({ message: error })
            return { tables: await loadTables(root) }
        } catch (error) {
            console.error(error)
            return reply
                .code(503)
                .send({ message: '保存を確認できません。ファイル形式と書き込み権限を確認し、再読み込みしてください' })
        } finally {
            saving = false
        }
    },
)

try {
    await app.listen({ port, host })
} catch (error) {
    if ((error as NodeJS.ErrnoException).code !== 'EADDRINUSE' || !process.argv.includes('--open')) throw error
    const response = await fetch(address + '/api/index', { signal: AbortSignal.timeout(3000) })
    if (!response.ok || !(await response.json()).tables) throw error
}
console.log('SampleGame Dev Portal  ' + address + '  (Ctrl+C to stop)')
if (process.argv.includes('--open') && process.platform === 'win32') execFile('explorer.exe', [address])
