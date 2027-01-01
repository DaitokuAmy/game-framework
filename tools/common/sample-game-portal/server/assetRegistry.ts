import { readFile, realpath, rename, unlink, writeFile } from 'node:fs/promises'
import { createHash, randomUUID } from 'node:crypto'
import { resolve } from 'node:path'
import {
    registryFile,
    assetCategories,
    assetColumns,
    assetStatuses,
    deliverableKinds,
    type AssetEntry,
    type AssetRegistry,
} from '../shared/assetRegistry.ts'

function revision(text: string) {
    return createHash('sha256').update(text).digest('hex')
}

export async function loadAssetRegistry(root: string): Promise<AssetRegistry> {
    const text = await readFile(resolve(root, registryFile), 'utf8')
    const { records } = JSON.parse(text)
    if (!Array.isArray(records)) throw new Error('アセットリストの形式が不正です')
    return { records, revision: revision(text) }
}

export function validateAssetEntry(entry: AssetEntry) {
    if (
        !entry ||
        !Object.hasOwn(assetCategories, entry.category) ||
        typeof entry.id !== 'string' ||
        !/^\d{4}$/.test(entry.id) ||
        !Object.hasOwn(assetStatuses, entry.status)
    ) {
        return '種別、4桁のID、状態を確認してください'
    }
    if (
        typeof entry.name !== 'string' ||
        !entry.name.trim() ||
        typeof entry.description !== 'string' ||
        !Array.isArray(entry.assets)
    )
        return '呼び名と制作内容を確認してください'
    if (
        entry.details !== undefined &&
        (!entry.details ||
            typeof entry.details !== 'object' ||
            Array.isArray(entry.details) ||
            Object.entries(entry.details).some(
                ([key, value]) => !Object.hasOwn(assetColumns[entry.category], key) || typeof value !== 'string',
            ))
    ) {
        return '種別ごとの項目を確認してください'
    }
    const paths = new Set<string>()
    for (const item of entry.assets) {
        if (
            !item ||
            !Object.hasOwn(deliverableKinds, item.kind) ||
            typeof item.label !== 'string' ||
            !item.label.trim() ||
            typeof item.note !== 'string' ||
            typeof item.path !== 'string'
        )
            return '成果物の種類、呼び名、パスを確認してください'
        const prefix = item.kind === 'unity' ? 'Assets/' : 'art-source/sample-game/'
        if (
            !item.path.startsWith(prefix) ||
            item.path.split('/').some((part) => !part || part === '.' || part === '..') ||
            /[\\:\x00-\x1f]/.test(item.path)
        )
            return '成果物にはリポジトリからの相対パスを入力してください'
        if (paths.has(item.path)) return '同じ成果物のパスが重複しています'
        paths.add(item.path)
    }
    return ''
}

export async function saveAssetEntry(
    root: string,
    expected: string,
    entries: AssetEntry[],
    create: boolean,
    removals: string[],
) {
    const path = resolve(root, registryFile)
    const conflict = 'アセットリストが更新されました。入力内容を控えてから再読み込みしてください。'
    if ((await realpath(path)) !== path) return conflict
    const original = await readFile(path, 'utf8')
    if (revision(original) !== expected) return conflict
    const { records } = JSON.parse(original) as { records: AssetEntry[] }
    for (const entry of entries) {
        const index = records.findIndex((item) => item.category === entry.category && item.id === entry.id)
        if (create && index !== -1) return '同じ種別にこのIDが登録されています'
        if (!create && index === -1) return '編集対象のIDが見つかりません'
        const record: AssetEntry = {
            category: entry.category,
            id: entry.id,
            name: entry.name.trim(),
            description: entry.description,
            status: entry.status,
            ...(entry.details && { details: entry.details }),
            assets: entry.assets.map(({ kind, label, path, note }) => ({ kind, label: label.trim(), path, note })),
        }
        if (create) records.push(record)
        else records[index] = record
    }
    const removed = new Set(removals)
    const remaining = records.filter((record) => !removed.has(record.category + '/' + record.id))
    if (records.length - remaining.length !== removed.size) return '削除する登録が見つかりません'
    const temp = path + '.' + randomUUID() + '~'
    try {
        await writeFile(temp, JSON.stringify({ records: remaining }, null, 2) + '\n', { encoding: 'utf8', flag: 'wx' })
        if ((await readFile(path, 'utf8')) !== original) return conflict
        await rename(temp, path)
        return ''
    } finally {
        await unlink(temp).catch((error) => {
            if (error.code !== 'ENOENT') throw error
        })
    }
}
