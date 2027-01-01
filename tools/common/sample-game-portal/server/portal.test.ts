import { test } from 'node:test'
import assert from 'node:assert/strict'
import { mkdtemp, mkdir, writeFile, readFile, rm, readdir } from 'node:fs/promises'
import { tmpdir } from 'node:os'
import { resolve } from 'node:path'
import { fileURLToPath } from 'node:url'
import { applyEdits, loadTables, patchTable, checkEdits, prepareRows } from './tables.ts'
import { documentRevision, saveDocument } from './documents.ts'
import { readStories } from './catalog.ts'

test('Unity のメタデータ・ID・子テーブル・改行を維持して指定セルだけを更新する', () => {
    const source = [
        '%YAML 1.1',
        '--- !u!114 &11400000',
        'MonoBehaviour:',
        '  _records:',
        '  - _id: 0001',
        '    _name: sample',
        '    _power: 12',
        '    _items:',
        '    - _parts:',
        '      - _id: 0001',
        '        _power: 12',
        '',
    ].join('\r\n')
    const value = '日本語: "test"\n次の行'
    const next = patchTable('machine-gun', source, [
        { id: '0001', field: '_name', value },
        { id: '0001', field: '_power', value: '42' },
    ])
    assert.equal(next, source.replace('sample', JSON.stringify(value)).replace('_power: 12', '_power: 42'))
})

test('実テーブルの参照・範囲・固定項目・重複編集を検証する', async () => {
    const tables = await loadTables(fileURLToPath(new URL('../../../../', import.meta.url)))
    const mission = tables.find((t) => t.key === 'mission')!
    const id = mission.rows[0]._id
    const reference = { id, field: '_battleStageId', value: String(mission.rows[0]._battleStageId) }
    assert.equal(checkEdits(tables, mission, [reference]), '')
    assert.ok(checkEdits(tables, mission, [{ ...reference, value: 'invalid' }]))
    assert.ok(checkEdits(tables, mission, [{ id, field: '_sniperInterval', value: '1' }]))
    assert.ok(checkEdits(tables, mission, [{ id, field: '_id', value: 'test' }]))
    assert.ok(checkEdits(tables, mission, [reference, reference]))
})

test('種別別の武器と標準装備の参照を検証し、補正と初期所持の型を保つ', async (t) => {
    const source = fileURLToPath(new URL('../../../../', import.meta.url))
    const tables = await loadTables(source)
    const laser = tables.find((table) => table.key === 'laser')!
    const gun = tables.find((table) => table.key === 'machine-gun')!
    const loadout = tables.find((table) => table.key === 'loadout')!
    assert.equal(checkEdits(tables, loadout, []), '')
    const values = Object.fromEntries(Object.entries(laser.rows[0]).map(([field, value]) => [field, String(value)]))
    const duplicate = prepareRows(laser, { additions: [], create: { ...values, _id: gun.rows[0]._id } }, tables)
    assert.match(checkEdits(tables, duplicate, []), /武器 ID/)
    assert.throws(() => prepareRows(laser, {
        additions: [], replace: true, create: { ...values, _interval: '100000' },
    }, tables), /有効な命中/)

    const root = await mkdtemp(resolve(tmpdir(), 'sample-game-portal-'))
    t.after(() => rm(root, { recursive: true, force: true }))
    await mkdir(resolve(root, laser.path, '..'), { recursive: true })
    await writeFile(resolve(root, laser.path), await readFile(resolve(source, laser.path)))
    const changes = { additions: [], replace: true, create: { ...values, _initiallyOwned: 'false', _powerBonuses: '0, 3' } }
    assert.equal(checkEdits(tables, prepareRows(laser, changes, tables), []), '')
    assert.equal(await applyEdits(root, laser, [], changes), '')
    const saved = JSON.parse(await readFile(resolve(root, laser.path), 'utf8')).records[0]
    assert.equal(saved.initiallyOwned, false)
    assert.deepEqual(saved.powerBonuses, [0, 3])
})

test('画像付き文書の競合時に外部編集と既存画像を保護する', async (t) => {
    const root = await mkdtemp(resolve(tmpdir(), 'sample-game-portal-'))
    t.after(() => rm(root, { recursive: true, force: true }))
    await mkdir(resolve(root, 'notes'))
    const path = 'notes/test.md'
    const page = { title: 'Test', path, modified: 0, body: 'original', revision: documentRevision('original') }
    await writeFile(resolve(root, path), page.body)
    const image = {
        path: 'img/4fbbee03-98da-4ae9-b0df-a8984476433b.png',
        data: 'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jRZkAAAAASUVORK5CYII=',
    }
    const change = { ...page, body: '![](' + image.path + ')', attachments: [image] }
    assert.equal(await saveDocument(root, page, change), '')
    assert.deepEqual(await readFile(resolve(root, 'notes', image.path)), Buffer.from(image.data, 'base64'))
    assert.ok(await saveDocument(root, page, { ...change, body: 'stale' }))
    assert.equal(await readFile(resolve(root, path), 'utf8'), change.body)
    const fresh = { ...change, revision: documentRevision(change.body) }
    const another = { ...image, path: image.path.replace('4f', '5f') }
    await assert.rejects(
        saveDocument(root, page, {
            ...fresh,
            body: change.body + '![](' + another.path + ')',
            attachments: [another, image],
        }),
    )
    assert.deepEqual(await readdir(resolve(root, 'notes/img')), [image.path.slice(4)])
})

test('ワークフローの最新状態と tasks.md のチェック状況を集計する', () => {
    const base = { modified: 0, revision: '', title: 'PBI' }
    const dir = 'backlog/sample-game/pbi-0001-demo/'
    const [story] = readStories([
        { ...base, path: dir + 'README.md', body: '- 状態: 未着手\n## ワークフロー実行\n- 状態: 進行中' },
        { ...base, path: dir + 'tasks.md', body: '- [x] 仕様\n- [ ] 実装' },
    ])
    assert.equal(story.status, '進行中')
    assert.deepEqual(
        story.tasks.map((task) => task.done),
        [true, false],
    )
})

test('PBI の tasks を優先し、空配列、旧形式、重複 ID、構文エラーを区別する', () => {
    const dir = 'backlog/sample-game/pbi-0001-demo/'
    const page = { path: dir + 'README.md', modified: 0, revision: '', title: 'PBI', body: '' }
    const read = (body: string) => readStories([page], new Map([[dir + 'pbi.json', body]]))[0]
    const kickoff = { tasks: [{ title: '以前のタスク', status: 'todo' }] }
    const tasks = [
        { id: '0002', title: '照射', status: 'inProgress', section: 'art3d', supportSections: ['engineer', 'sound'] },
        { id: '0001', title: '切り替え', status: 'done' },
    ]
    const story = read(JSON.stringify({ kickoff, tasks }))
    assert.deepEqual(story.tasks, [
        { ...tasks[0], done: false },
        { ...tasks[1], done: true },
    ])
    assert.deepEqual(read(JSON.stringify({ kickoff, tasks: [] })).tasks, [])
    assert.equal(read(JSON.stringify({ kickoff })).tasks[0].title, '以前のタスク')
    assert.ok(read(JSON.stringify({ tasks: [tasks[0], tasks[0]] })).taskError)
    for (const section of ['unknown', 'engineer']) {
        assert.ok(read(JSON.stringify({ tasks: [{ ...tasks[0], section }] })).taskError)
    }
    assert.ok(read('{').taskError)
})

test('gftable の変更セルだけを書き換え、JSON の型と先頭ゼロを保つ', () => {
    const text =
        '{"schema":"battle-machine-gun","records":[{"id":"0001","name":"old","power":2,"blastRadius":0.0,"extra":[{"id":"0002"}]}]}'
    const result = patchTable('machine-gun', text, [
        { id: '0001', field: '_power', value: '42' },
        { id: '0001', field: '_name', value: '日本語\n説明' },
    ])
    assert.equal(result, text.replace('"old"', JSON.stringify('日本語\n説明')).replace('"power":2', '"power":42'))
})
