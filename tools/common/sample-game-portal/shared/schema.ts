import type { Table } from './model.ts'

export const tableNames = {
    weapon: '武器',
    mission: 'ミッション',
    enemy: '敵機',
    loadout: '標準装備',
    player: 'プレイヤー',
    stage: 'ステージ',
}

export type RecordEditorKind = keyof typeof tableNames

export const sortieRoles: Record<string, string> = {
    '0': '遊撃兵',
    '1': '高速射手',
    '2': '爆撃兵',
    '3': '重装兵',
}

export const fieldNames: Record<string, string> = {
    _id: 'ID',
    _name: '名前',
    _description: '説明',
    _assetKey: '素材キー',
    _dataKey: 'データキー',
    _magazine: '装弾数',
    _power: '威力',
    _interval: '連射間隔 (秒)',
    _reloadDuration: '装填時間 (秒)',
    _blastRadius: '爆風半径',
    _health: '耐久値',
    _score: '撃破点',
    _role: '兵科',
    _armor: '装甲',
    _battleWeaponId: '武器 ID',
    _thumbnailAssetKey: 'サムネイル',
    _battleStageId: 'ステージ ID',
    _strikerBattleEnemyId: '突撃機 ID',
    _sniperBattleEnemyId: '狙撃機 ID',
    _commanderBattleEnemyId: '指揮機 ID',
    _initialCount: '初期機数',
    _sniperInterval: '狙撃機の間隔',
    _approachHeight: '追加高度',
}

// 参照元のテーブルと項目から、参照先の主キーを特定する。逆引きもこの定義を使う。
export const relations: Record<string, Record<string, string>> = {
    mission: {
        _battleStageId: 'stage',
        _strikerBattleEnemyId: 'enemy',
        _sniperBattleEnemyId: 'enemy',
        _commanderBattleEnemyId: 'enemy',
    },
    loadout: { _battleWeaponId: 'weapon' },
}

export function fieldType(key: string, field: string, table?: Table) {
    if (field === '_id') return 'fixed'
    if (!Object.hasOwn(tableNames, key)) return table?.fieldKinds?.[field] ?? 'fixed'
    if (Object.hasOwn(relations[key] ?? {}, field)) return 'reference'
    if (['_name', '_description'].includes(field)) return 'text'
    if (['_interval', '_reloadDuration', '_blastRadius', '_approachHeight'].includes(field)) return 'float'
    if (['_power', '_magazine', '_health', '_score', '_initialCount', '_sniperInterval', '_armor'].includes(field))
        return 'int'
    return 'fixed'
}

export function validate(key: string, field: string, value: string, tables: Table[]) {
    const kind = fieldType(
        key,
        field,
        tables.find((table) => table.key === key),
    )
    if (kind === 'fixed') return '固定項目です'
    if (kind === 'reference') {
        const target = tables.find((t) => t.key === relations[key][field])
        return target?.rows.some((row) => row._id === value) ? '' : '参照先の ID が見つかりません'
    }
    if (kind === 'text') {
        if (field === '_name' && !value.trim()) return '名前を入力してください'
        return value.length > 1000 || value.includes('\0') ? '1000 文字以内のテキストを入力してください' : ''
    }
    if (kind === 'boolean') return /^(true|false)$/.test(value) ? '' : 'true または false を入力してください'
    if (kind === 'number') return value.trim() && Number.isFinite(Number(value)) ? '' : '数値を入力してください'
    const number = kind === 'int' ? Number(value) : Math.fround(Number(value))
    const min = ['_score', '_blastRadius', '_approachHeight'].includes(field) ? 0 : field === '_sniperInterval' ? 2 : 1
    if (kind === 'int')
        return /^\d+$/.test(value) && number >= min && number <= 2147483647 ? '' : min + ' 以上の整数を入力してください'
    if (
        !/^(?:\d+\.?\d*|\.\d+)(?:e[+-]?\d+)?$/i.test(value) ||
        !Number.isFinite(number) ||
        number < 0 ||
        (min && number === 0)
    )
        return min ? '正の数を入力してください' : '0 以上の数を入力してください'
    return ''
}

export const recordDefaults: Record<RecordEditorKind, Record<string, string>> = {
    mission: {
        _id: '',
        _name: '',
        _description: '',
        _thumbnailAssetKey: '',
        _battleStageId: '',
        _strikerBattleEnemyId: '',
        _sniperBattleEnemyId: '',
        _commanderBattleEnemyId: '',
        _initialCount: '8',
        _sniperInterval: '5',
        _approachHeight: '0',
    },
    enemy: { _id: '', _assetKey: '', _health: '1', _score: '0' },
    weapon: {
        _id: '',
        _name: '',
        _assetKey: '',
        _dataKey: '',
        _magazine: '1',
        _power: '1',
        _interval: '1',
        _reloadDuration: '1',
        _blastRadius: '0',
    },
    loadout: { _id: '', _role: '', _armor: '1', _battleWeaponId: '' },
    player: { _id: '', _assetKey: '', _dataKey: '' },
    stage: { _id: '', _assetKey: '', _dataKey: '' },
}

const assetKeyPatterns: Record<string, RegExp> = {
    enemy: /^enm_\d{4}_\d{2}$/,
    weapon: /^wpn_\d{4}_\d{2}$/,
    player: /^chr_\d{4}_\d{2}$/,
    stage: /^\d{4}$/,
}

export function validateRecord(key: string, values: Record<string, string>, tables: Table[]) {
    const defaults = Object.hasOwn(recordDefaults, key) ? recordDefaults[key as RecordEditorKind] : undefined
    if (!defaults || !values || Object.keys(values).length !== Object.keys(defaults).length)
        return '項目の構成が不正です'
    for (const field of Object.keys(defaults)) {
        const value = values[field]
        if (typeof value !== 'string') return '項目の形式が不正です'
        let issue = ''
        switch (field) {
            case '_id':
                if (
                    !(
                        ['mission', 'stage', 'player'].includes(key) ? new RegExp('^' + key + '_\\d{3}$') : /^\d{4}$/
                    ).test(value)
                )
                    issue = 'ID の形式を確認してください'
                break
            case '_assetKey':
                if (!assetKeyPatterns[key]?.test(value)) issue = '素材キーの形式を確認してください'
                break
            case '_thumbnailAssetKey':
                if (value && !/^\d{4}$/.test(value)) issue = 'サムネイルキーは4桁で入力してください'
                break
            case '_dataKey':
                if ((key !== 'stage' || value) && !/^\d{4}$/.test(value)) issue = 'データキーは4桁で入力してください'
                break
            case '_role':
                if (!Object.hasOwn(sortieRoles, value)) issue = '兵科を選択してください'
                else if (
                    tables
                        .find((table) => table.key === key)
                        ?.rows.some((row) => row._id !== values._id && row._role === value)
                )
                    issue = 'その兵科はすでに登録されています'
                break
            default:
                issue = validate(key, field, value, tables)
        }
        if (issue) return (fieldNames[field] ?? field) + ' · ' + issue
    }
    return ''
}
