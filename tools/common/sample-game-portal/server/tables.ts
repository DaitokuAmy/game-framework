import { readFile, writeFile, realpath, rename, unlink, readdir } from 'node:fs/promises'
import { createHash, randomUUID } from 'node:crypto'
import { resolve } from 'node:path'
import { isDeepStrictEqual } from 'node:util'
import { parseDocument, isScalar } from 'yaml'
import type { Cell, Edit, RowChanges, Table } from '../shared/model.ts'
import { fieldType, tableNames, validate, relations, validateRecord, isWeaponTable, isWeaponBonusField } from '../shared/schema.ts'

const tableDirectory = 'Assets/SampleGame/Gameplay/Table'

export async function loadTables(root: string): Promise<Table[]> {
    const files = await readdir(resolve(root, tableDirectory), { withFileTypes: true })
    const paths = files
        .filter((file) => file.isFile() && file.name.endsWith('.gftable'))
        .map((file) => tableDirectory + '/' + file.name)
        .sort()
    const tables = await Promise.all(
        paths.map(async (path) => {
            const data = await readFile(resolve(root, path), 'utf8')
            const { schema } = JSON.parse(data.replace(/^\uFEFF/, ''))
            if (typeof schema !== 'string' || !/^[\w.-]+$/.test(schema)) throw new Error(path + ' の schema が不正です')
            const shortKey = schema.replace(/^battle-/, '')
            const known = schema === 'battle-' + shortKey && Object.hasOwn(tableNames, shortKey)
            const key = known ? shortKey : schema
            const { records } = parseGfTable(key, data)
            const fieldKinds: NonNullable<Table['fieldKinds']> = {}
            const fields = new Set(records.flatMap((record) => Object.keys(record)))
            for (const field of fields) {
                const values = records
                    .filter((record) => Object.hasOwn(record, field))
                    .map((record) => typeof record[field])
                if (values.every((kind) => kind === 'string')) fieldKinds['_' + field] = 'text'
                else if (values.every((kind) => kind === 'number')) fieldKinds['_' + field] = 'number'
                else if (values.every((kind) => kind === 'boolean')) fieldKinds['_' + field] = 'boolean'
            }
            return {
                key,
                title: known ? tableNames[shortKey as keyof typeof tableNames] : schema,
                path,
                fieldKinds,
                rows: records.map((record) => displayValue(record) as Table['rows'][number]),
                revision: revision(data),
            }
        }),
    )
    for (const [key, title] of Object.entries(tableNames)) {
        if (tables.some((table) => table.key === key)) continue
        const name = 'dat_gameplay_battle_' + key + '_table.asset'
        if (!files.some((file) => file.isFile() && file.name === name)) continue
        const path = tableDirectory + '/' + name
        const data = await readFile(resolve(root, path), 'utf8')
        tables.push({ key, title, path, fieldKinds: {}, rows: parseTable(data).rows, revision: revision(data) })
    }
    if (new Set(tables.map((table) => table.key)).size !== tables.length)
        throw new Error('テーブルの schema が重複しています')
    return tables
}

export function checkEdits(tables: Table[], table: Table, edits: Edit[]) {
    for (const source of tables) {
        const ids = source.rows.map((row) => row._id)
        if (ids.some((id) => !id) || new Set(ids).size !== ids.length)
            return source.title + ' の ID が未設定または重複しています'
    }
    const weaponIds = tables.filter((source) => isWeaponTable(source.key))
        .flatMap((source) => (source.key === table.key ? table : source).rows.map((row) => row._id))
    if (new Set(weaponIds).size !== weaponIds.length) return '武器 ID は武器種別をまたいで一意にしてください'
    const rows = structuredClone(table.rows)
    const seen = new Set<string>()
    for (const edit of edits) {
        const row = rows.find((r) => r._id === edit?.id)
        if (
            !row ||
            typeof edit.field !== 'string' ||
            !Object.hasOwn(row, edit.field) ||
            typeof row[edit.field] !== 'string' ||
            typeof edit.value !== 'string'
        )
            return '編集対象が不正です'
        const key = edit.id + '/' + edit.field
        if (seen.has(key)) return '編集する項目が重複しています'
        seen.add(key)
        const issue = validate(table.key, edit.field, edit.value, tables)
        if (issue) return issue
        row[edit.field] = edit.value
    }
    for (const row of rows) {
        for (const field of Object.keys(relations[table.key] ?? {})) {
            const id = row[field]
            if (typeof id !== 'string' || validate(table.key, field, id, tables))
                return row._id + ' の参照先を確認してください'
        }
    }
    return ''
}

function revision(text: string) {
    return createHash('sha256').update(text).digest('hex')
}

function parseTable(text: string) {
    // Unity のタグ行を避け、先頭ゼロを含む ID も文字列として取得する。
    const offset = text.indexOf('\nMonoBehaviour:')
    if (offset < 0 || !text.startsWith('%YAML')) throw new Error('Unity のテキスト形式が必要です')
    const doc = parseDocument(text.slice(offset), { schema: 'failsafe' })
    if (doc.errors.length) throw doc.errors[0]
    const rows: Table['rows'] = doc.toJS().MonoBehaviour._records
    if (!Array.isArray(rows)) throw new Error('レコードの形式が不正です')
    return { doc, offset, rows }
}

function displayValue(value: unknown): Cell {
    if (Array.isArray(value)) return value.map(displayValue)
    if (value && typeof value === 'object') {
        return Object.fromEntries(Object.entries(value).map(([field, cell]) => ['_' + field, displayValue(cell)]))
    }
    return value == null ? '' : String(value)
}

function parseGfTable(key: string, text: string) {
    const source = JSON.parse(text.replace(/^\uFEFF/, ''))
    if (
        source?.schema !== (Object.hasOwn(tableNames, key) ? 'battle-' + key : key) ||
        !Array.isArray(source.records) ||
        !source.records.every((record: { id?: unknown }) => typeof record?.id === 'string')
    ) {
        throw new Error('gftable の schema または records が不正です')
    }
    return source as { schema: string; records: Record<string, unknown>[] }
}

function patchGfTable(key: string, text: string, edits: Edit[]) {
    const source = parseGfTable(key, text)
    const doc = parseDocument(text)
    if (doc.errors.length) throw doc.errors[0]
    const patches = edits.map((edit) => {
        const index = source.records.findIndex((record) => record.id === edit.id)
        const field = edit.field.slice(1)
        const node = doc.getIn(['records', index, field], true)
        const kind = fieldType(key, edit.field)
        if (!isScalar(node) || !node.range || (kind === 'fixed' && Object.hasOwn(tableNames, key)))
            throw new Error('編集対象が不正です')
        const value =
            typeof node.value === 'number'
                ? Number(edit.value)
                : typeof node.value === 'boolean'
                  ? edit.value === 'true'
                  : edit.value
        source.records[index][field] = value
        return { start: node.range[0], end: node.range[1], encoded: JSON.stringify(value) }
    })
    let result = text
    for (const patch of patches.sort((a, b) => b.start - a.start)) {
        result = result.slice(0, patch.start) + patch.encoded + result.slice(patch.end)
    }
    if (!isDeepStrictEqual(parseGfTable(key, result), source)) throw new Error('保存データの再検証に失敗しました')
    return result
}

export function patchTable(key: string, text: string, edits: Edit[]) {
    if (!text.startsWith('%YAML')) return patchGfTable(key, text, edits)
    const { doc, offset, rows } = parseTable(text)
    const patches = edits.map((edit) => {
        const index = rows.findIndex((row) => row._id === edit.id)
        const node = doc.getIn(['MonoBehaviour', '_records', index, edit.field], true)
        if (!isScalar(node) || !node.range) throw new Error('単一の値を持つ項目のみ保存できます')
        const kind = fieldType(key, edit.field)
        const numeric = kind === 'int' || kind === 'float'
        const value = numeric ? String(Number(edit.value)) : edit.value
        rows[index][edit.field] = value
        // 文字列は引用し、改行や YAML 制御文字もセル内に閉じる。
        const encoded = numeric ? value : JSON.stringify(value)
        return { start: offset + node.range[0], end: offset + node.range[1], encoded }
    })
    let result = text
    for (const patch of patches.sort((a, b) => b.start - a.start)) {
        result = result.slice(0, patch.start) + patch.encoded + result.slice(patch.end)
    }
    if (!isDeepStrictEqual(parseTable(result).rows, rows)) throw new Error('保存データの再検証に失敗しました')
    return result
}

export function prepareRows(table: Table, changes: RowChanges, tables: Table[] = []): Table {
    if (!Array.isArray(changes.additions) || (changes.order !== undefined && !Array.isArray(changes.order))) {
        throw new Error('行の変更形式が不正です')
    }
    const rows = table.rows.filter((row) => row._id !== changes.remove)
    if (changes.remove !== undefined) {
        if (typeof changes.remove !== 'string' || rows.length === table.rows.length)
            throw new Error('削除する行が見つかりません')
        if (table.key === 'player' && changes.remove === 'player_001')
            throw new Error('player_001 はバトル開始時に使用されるため削除できません')
        if (table.key === 'loadout') throw new Error('各兵科の標準装備は出撃時に必要なため削除できません')
        for (const source of tables) {
            const fields = Object.entries(relations[source.key] ?? {}).filter(([, target]) => target === table.key)
            if (source.rows.some((row) => fields.some(([field]) => row[field] === changes.remove))) {
                throw new Error(source.title + 'から参照されているため削除できません')
            }
        }
    }
    if (changes.create !== undefined) {
        const issue = validateRecord(table.key, changes.create, tables)
        if (issue) throw new Error(issue)
        const index = rows.findIndex((row) => row._id === changes.create!._id)
        if (changes.replace && index < 0) throw new Error('編集する行が見つかりません')
        if (!changes.replace && index >= 0) throw new Error('ID が重複しています')
        if (changes.replace) rows[index] = { ...rows[index], ...changes.create } as Table['rows'][number]
        else rows.push(changes.create as Table['rows'][number])
    }
    const ids = new Set(rows.map((row) => row._id))
    for (const addition of changes.additions) {
        const source = table.rows.find((row) => row._id === addition?.copyFrom)
        const pattern =
            table.key === 'mission'
                ? /^mission_\d{3}$/
                : table.key === 'stage'
                  ? /^stage_\d{3}$/
                  : table.key === 'player'
                    ? /^player_\d{3}$/
                    : /^\d{4}$/
        if (typeof addition?.id !== 'string' || !source || !pattern.test(addition.id) || ids.has(addition.id)) {
            throw new Error('追加する行の ID と複製元を確認してください')
        }
        if (table.key === 'loadout') throw new Error('標準装備は兵科ごとに1行のため複製できません')
        ids.add(addition.id)
        rows.push({ ...source, _id: addition.id })
    }
    if (
        changes.order &&
        (changes.order.length !== rows.length ||
            new Set(changes.order).size !== rows.length ||
            changes.order.some((id) => !ids.has(id)))
    ) {
        throw new Error('保存順に不足または重複があります')
    }
    return { ...table, rows }
}

export async function applyEdits(root: string, table: Table, edits: Edit[], changes?: RowChanges) {
    const file = resolve(root, table.path)
    const conflict = 'ファイルが更新されました。再読み込みしてください'
    if ((await realpath(file)) !== file) return 'リンク先には保存できません'
    const original = await readFile(file, 'utf8')
    if (revision(original) !== table.revision) return conflict
    let text = original
    if (changes && (changes.additions.length || changes.order || changes.create || changes.remove)) {
        const source = parseGfTable(table.key, original)
        const records = new Map(source.records.map((record) => [record.id, record]))
        if (changes.remove) records.delete(changes.remove)
        if (changes.create) {
            const row = Object.fromEntries(
                Object.entries(changes.create).map(([field, value]) => {
                    const kind = fieldType(table.key, field)
                    return [
                        field.slice(1),
                        isWeaponTable(table.key) && isWeaponBonusField(field) ? value.split(',').map(Number)
                            : kind === 'boolean' ? value === 'true'
                            : kind === 'int' || kind === 'float' || field === '_role' ? Number(value) : value,
                    ]
                }),
            )
            records.set(row.id, { ...records.get(row.id), ...row })
        }
        for (const addition of changes.additions) {
            records.set(addition.id, { ...records.get(addition.copyFrom), id: addition.id })
        }
        source.records = (changes.order ?? [...records.keys()]).map((id) => records.get(id)!)
        const newline = original.includes('\r\n') ? '\r\n' : '\n'
        text = (JSON.stringify(source, null, 2) + '\n').replaceAll('\n', newline)
    }
    const result = patchTable(table.key, text, edits)
    // 同じディレクトリ内で置換する。末尾の ~ は Unity のインポート対象外。
    const temp = file + '.' + randomUUID() + '~'
    try {
        await writeFile(temp, result, { encoding: 'utf8', flag: 'wx' })
        if ((await readFile(file, 'utf8')) !== original) return conflict
        await rename(temp, file)
        return ''
    } finally {
        await unlink(temp).catch((error) => {
            if (error.code !== 'ENOENT') throw error
        })
    }
}
