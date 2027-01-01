export const registryFile =
    'docs/art/asset-management/features/sample-game/art-asset-management-sample-game-asset-registry.json'

export const assetCategories = {
    character: 'キャラクター',
    enemy: '敵機',
    weapon: '武器',
    stage: 'ステージ',
    field: 'フィールド',
    'mission-thumbnail': 'ミッション用サムネイル',
    'character-motion': 'キャラクターモーション',
    'particle-system': 'ParticleSystem',
}

export const assetColumns: Record<keyof typeof assetCategories, Record<string, string>> = {
    character: { equipment: '装備・構成' },
    enemy: { variants: '機体バリエーション' },
    weapon: { usage: '用途' },
    stage: { scene: 'シーン', fieldId: 'フィールド ID' },
    field: { environment: '環境', usage: '用途' },
    'mission-thumbnail': { purpose: '表示用途' },
    'character-motion': { characterId: 'キャラクター ID', clip: 'クリップ名' },
    'particle-system': { improvement: '改修方針' },
}

export const assetStatuses = {
    pending: '未着手',
    'in-progress': '着手中',
    integrated: '組み込み完了',
    checked: 'チェック完了',
}

export const deliverableKinds = {
    art: 'アート・参照資料',
    model: '3D制作',
    motion: 'モーション制作',
    source: '制作原本',
    unity: 'Unity組み込み',
}

export interface AssetDeliverable {
    kind: keyof typeof deliverableKinds
    label: string
    path: string
    note: string
}

export interface AssetEntry {
    category: keyof typeof assetCategories
    id: string
    name: string
    description: string
    status: keyof typeof assetStatuses
    assets: AssetDeliverable[]
    details?: Record<string, string>
}

export interface AssetRegistry {
    records: AssetEntry[]
    revision: string
}
