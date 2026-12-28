import { useEffect, useState, type RefObject } from 'react'
import {
    ArrowLeft,
    ArrowUpRight,
    Plus,
    Save,
    Trash2,
    Crosshair,
    Target,
    ChevronRight,
    Shield,
    MapPin,
    User,
    Zap,
} from 'lucide-react'
import type { Catalog, RowChanges, Table } from '../shared/model'
import {
    fieldNames,
    isWeaponBonusField,
    isWeaponTable,
    recordDefaults,
    relations,
    sortieRoles,
    validateRecord,
    type RecordEditorKind,
} from '../shared/schema'
import { Filter, matches } from './ui'

export const recordEditors = [
    {
        key: 'missions',
        kind: 'mission',
        title: 'バトルミッション',
        description: '出撃先・敵編成・出現設定',
        icon: Crosshair,
    },
    { key: 'enemies', kind: 'enemy', title: '敵機', description: '機体の素材・耐久値・撃破点', icon: Target },
    { key: 'machine-guns', kind: 'machine-gun', title: 'マシンガン', description: '装弾数・威力・連射間隔', icon: Zap },
    { key: 'lasers', kind: 'laser', title: 'レーザー', description: 'エネルギー容量・消費量・照射性能', icon: Zap },
    { key: 'loadouts', kind: 'loadout', title: '標準装備', description: '兵科ごとの装甲とプレイヤー', icon: Shield },
    {
        key: 'players',
        kind: 'player',
        title: 'プレイヤー',
        description: 'キャラクターとActorDataの組み合わせ',
        icon: User,
    },
    { key: 'stages', kind: 'stage', title: 'ステージ', description: 'ミッションで使用するシーン', icon: MapPin },
] as const

export function RecordEditorDirectory({ tables }: { tables: Table[] }) {
    return (
        <>
            <div className="heading">
                <h1>マスター編集</h1>
            </div>
            <div className="record-directory">
                {recordEditors.map((editor) => (
                    <a className="panel record-directory-link" key={editor.key} href={'#master-edit/' + editor.key}>
                        <editor.icon size={22} />
                        <div>
                            <strong>{editor.title}</strong>
                            <small>{editor.description}</small>
                        </div>
                        <span>{tables.find((table) => table.key === editor.kind)?.rows.length ?? 0} 件</span>
                        <ChevronRight size={17} />
                    </a>
                ))}
            </div>
        </>
    )
}

interface Props {
    data: Catalog
    path: string
    kind: RecordEditorKind
    dirty: RefObject<boolean>
    busy: RefObject<boolean>
    update: (tables: Table[]) => void
}
const missionGroups = [
    { title: '基本情報', fields: ['_id', '_name', '_description', '_thumbnailAssetKey'] },
    {
        title: '出撃先と敵編成',
        fields: ['_battleStageId', '_strikerBattleEnemyId', '_sniperBattleEnemyId', '_commanderBattleEnemyId'],
    },
    { title: '出現設定', fields: ['_initialCount', '_sniperInterval', '_approachHeight'] },
]
const enemyGroups = [{ title: '敵機の設定', fields: ['_id', '_assetKey', '_health', '_score'] }]

const weaponIdentity = {
    title: '武器の基本情報',
    fields: ['_id', '_name', '_roleId', '_initiallyOwned', '_assetKey', '_dataKey'],
}
const weaponPerformance = ['_range', '_reloadDuration', '_blastRadius']
const weaponBonuses = {
    title: '段階別補正',
    fields: ['_powerBonuses', '_capacityBonuses', '_reloadBonuses', '_rangeBonuses'],
}

const configurations: Record<RecordEditorKind, { groups: typeof missionGroups; columns: string[] }> = {
    mission: { groups: missionGroups, columns: ['_name', '_battleStageId'] },
    enemy: { groups: enemyGroups, columns: ['_assetKey', '_health', '_score'] },
    'machine-gun': {
        groups: [
            weaponIdentity,
            { title: '性能', fields: ['_magazine', '_power', '_interval', ...weaponPerformance] },
            weaponBonuses,
        ],
        columns: ['_name', '_roleId', '_magazine', '_power'],
    },
    laser: {
        groups: [
            weaponIdentity,
            { title: '性能', fields: ['_capacity', '_consumption', '_damagePerSecond', '_interval', ...weaponPerformance] },
            weaponBonuses,
        ],
        columns: ['_name', '_roleId', '_capacity', '_damagePerSecond'],
    },
    loadout: {
        groups: [{ title: '兵科の標準装備', fields: ['_id', '_role', '_armor', '_battlePlayerId'] }],
        columns: ['_role', '_armor', '_battlePlayerId'],
    },
    player: {
        groups: [{ title: 'プレイヤーの設定', fields: ['_id', '_assetKey', '_dataKey'] }],
        columns: ['_assetKey', '_dataKey'],
    },
    stage: {
        groups: [{ title: 'ステージの設定', fields: ['_id', '_assetKey', '_dataKey'] }],
        columns: ['_assetKey', '_dataKey'],
    },
}

export function Records({ data, path, kind, dirty, busy, update }: Props) {
    const table = data.tables.find((item) => item.key === kind)
    const editor = recordEditors.find((item) => item.kind === kind)!
    const base = '#master-edit/' + editor.key
    const { groups, columns } = configurations[kind]
    const title = editor.title
    const canAdd =
        kind !== 'loadout' || Object.keys(sortieRoles).some((role) => !table?.rows.some((row) => row._role === role))
    const adding = path === 'new'
    const current = table?.rows.find((row) => row._id === path)
    const editing = adding || !!current
    const defaults = recordDefaults[kind]
    const [values, setValues] = useState<Record<string, string>>(() =>
        Object.fromEntries(
            Object.entries(defaults).map(([field, value]) => [
                field,
                current ? String(current[field] ?? value) : value,
            ]),
        ),
    )
    const [references, setReferences] = useState(data.tables)
    const [query, search] = useState('')
    const [error, setError] = useState('')
    const [saving, setSaving] = useState(false)
    useEffect(() => {
        let active = true
        async function refresh() {
            try {
                const response = await fetch('/api/index', { cache: 'no-store' })
                if (!response.ok) return
                const latest: Catalog = await response.json()
                if (active) setReferences(latest.tables)
            } catch {
                // 編集中の値と現在の候補を維持する。
            }
        }
        window.addEventListener('focus', refresh)
        return () => {
            active = false
            window.removeEventListener('focus', refresh)
        }
    }, [])
    const rows = (table?.rows ?? [])
        .filter((row) => matches(JSON.stringify(row), query))
        .sort((a, b) => a._id.localeCompare(b._id, undefined, { numeric: true }))
    async function save(changes: RowChanges) {
        if (!table || busy.current) return
        busy.current = true
        setSaving(true)
        setError('')
        try {
            const response = await fetch('/api/table', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ key: table.key, revision: table.revision, edits: [], changes }),
            })
            const result = await response.json()
            if (!response.ok) {
                setError(result.message)
                return
            }
            dirty.current = false
            update(result.tables)
            if (editing) location.hash = base
        } catch {
            setError('保存を確認できません。ファイルの状態を確認してください。')
        } finally {
            busy.current = false
            setSaving(false)
        }
    }
    function input(field: string) {
        const target = relations[kind]?.[field]
        const relatedEditor = recordEditors.find((item) => item.kind === target)
        const choices = references.find((item) => item.key === target)?.rows ?? []
        const value = values[field]
        const label = field === '_interval' && kind === 'laser' ? '命中間隔 (秒)' : fieldNames[field] ?? field
        const props = {
            value,
            'aria-label': label.replace(/ ID$/, ''),
            disabled: saving || (field === '_id' && !adding),
            onChange: (event: { target: { value: string } }) => {
                dirty.current = true
                setValues({ ...values, [field]: event.target.value })
                setError('')
            },
        }
        return (
            <div className={'record-field' + (field === '_description' ? ' full' : '')} key={field}>
                <label>
                    <span>{label.replace(/ ID$/, '')}</span>
                    {target ? (
                        <select {...props}>
                            <option value="">選択してください</option>
                            {value && !choices.some((row) => row._id === value) && (
                                <option value={value}>{value}（参照先なし）</option>
                            )}
                            {choices.map((row) => (
                                <option key={row._id} value={row._id}>
                                    {row._id}
                                </option>
                            ))}
                        </select>
                    ) : field === '_initiallyOwned' ? (
                        <select {...props}>
                            <option value="false">なし</option>
                            <option value="true">あり</option>
                        </select>
                    ) : field === '_role' ? (
                        <select {...props}>
                            <option value="">選択してください</option>
                            {Object.entries(sortieRoles).map(([role, name]) => (
                                <option
                                    key={role}
                                    value={role}
                                    disabled={role !== value && table?.rows.some((row) => row._role === role)}
                                >
                                    {name}
                                </option>
                            ))}
                        </select>
                    ) : field === '_description' ? (
                        <textarea {...props} rows={4} />
                    ) : (
                        <input
                            {...props}
                            placeholder={
                                field === '_id'
                                    ? ['mission', 'stage', 'player'].includes(kind)
                                        ? kind + '_001'
                                        : '0001'
                                    : isWeaponTable(kind) && isWeaponBonusField(field) ? '0, 2, 4' : undefined
                            }
                        />
                    )}
                </label>
                {relatedEditor && (
                    <div className="record-links">
                        {value && choices.some((row) => row._id === value) && (
                            <a
                                href={'#master-edit/' + relatedEditor.key + '/' + encodeURIComponent(value)}
                                target="_blank"
                                rel="noopener"
                            >
                                {relatedEditor.title}を編集
                                <ArrowUpRight size={14} />
                            </a>
                        )}
                        <a href={'#master-edit/' + relatedEditor.key + '/new'} target="_blank" rel="noopener">
                            {relatedEditor.title}を追加
                            <ArrowUpRight size={14} />
                        </a>
                    </div>
                )}
            </div>
        )
    }
    return (
        <>
            <div className="heading">
                <a
                    href={editing ? base : '#master-edit'}
                    className="icon"
                    aria-label={editing ? '一覧に戻る' : 'マスター編集に戻る'}
                >
                    <ArrowLeft />
                </a>
                <h1>
                    {title}
                    {editing && (adding ? 'を追加' : 'を編集')}
                </h1>
                {!editing && canAdd && (
                    <a className="btn primary" href={base + '/new'}>
                        <Plus />
                        追加
                    </a>
                )}
            </div>
            {error && (
                <p role="alert" className="error">
                    {error}
                </p>
            )}
            {!table || (path && !editing) ? (
                <div className="empty">対象のレコードが見つかりません。</div>
            ) : adding && !canAdd ? (
                <p className="empty">全兵科の標準装備が登録済みです。一覧から既存の行を編集できます。</p>
            ) : editing ? (
                <form
                    className="record-form"
                    onSubmit={(event) => {
                        event.preventDefault()
                        const issue = validateRecord(kind, values, references)
                        if (issue) setError(issue)
                        else void save({ additions: [], create: values, replace: !adding })
                    }}
                >
                    {groups.map((group) => (
                        <section className="panel" key={group.title}>
                            <header>
                                <h2>{group.title}</h2>
                            </header>
                            <div className="record-fields">{group.fields.map(input)}</div>
                        </section>
                    ))}
                    <div className="row record-actions">
                        <a className="btn" href={base}>
                            キャンセル
                        </a>
                        <button type="submit" className="btn primary" disabled={saving}>
                            <Save />
                            {saving ? '保存中…' : '保存'}
                        </button>
                    </div>
                </form>
            ) : (
                <section className="panel record-list">
                    <div className="toolbar">
                        <Filter value={query} set={search} placeholder="ID・名前・素材キーで検索" />
                        <small>{rows.length} 件</small>
                    </div>
                    <table>
                        <thead>
                            <tr>
                                <th>ID</th>
                                {columns.map((field) => (
                                    <th key={field}>{fieldNames[field]}</th>
                                ))}
                                <th>操作</th>
                            </tr>
                        </thead>
                        <tbody>
                            {rows.map((row) => (
                                <tr key={row._id}>
                                    <td>{row._id}</td>
                                    {columns.map((field, index) => {
                                        const raw = String(row[field] ?? '')
                                        const value = field === '_role' ? (sortieRoles[raw] ?? raw) : raw
                                        return (
                                            <td key={field}>
                                                {index === 0 ? (
                                                    <a href={base + '/' + encodeURIComponent(row._id)}>
                                                        {value || '—'}
                                                    </a>
                                                ) : (
                                                    value || '—'
                                                )}
                                            </td>
                                        )
                                    })}
                                    <td>
                                        <div className="row">
                                            <a className="btn" href={base + '/' + encodeURIComponent(row._id)}>
                                                編集
                                            </a>
                                            {kind !== 'loadout' && !(kind === 'player' && row._id === 'player_001') && (
                                                <button
                                                    className="icon"
                                                    aria-label={row._id + ' を削除'}
                                                    title="削除"
                                                    disabled={saving}
                                                    onClick={() => {
                                                        if (confirm(row._id + ' を削除しますか？'))
                                                            void save({ additions: [], remove: row._id })
                                                    }}
                                                >
                                                    <Trash2 size={17} />
                                                </button>
                                            )}
                                        </div>
                                    </td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                    {!rows.length && <p className="empty">対象のレコードがありません。</p>}
                </section>
            )}
        </>
    )
}
