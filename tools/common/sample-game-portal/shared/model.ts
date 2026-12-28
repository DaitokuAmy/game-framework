export interface Entry {
    path: string
    modified: number
}
export interface Attachment {
    path: string
    data: string
}
export interface Page extends Entry {
    revision: string
    title: string
    body: string
}
export interface Artwork extends Entry {
    bytes: number
    format: string
    category: string
}
export const taskSections = {
    planner: 'プランナー',
    uiDesigner: 'UIデザイナー',
    art2d: '2Dアート',
    art3d: '3Dアート',
    engineer: 'エンジニア',
    sound: 'サウンド',
} as const
type TaskSection = keyof typeof taskSections

export interface StoryTask {
    id?: string
    title: string
    status: string
    done: boolean
    section?: TaskSection
    supportSections?: TaskSection[]
}
export interface Story {
    id: string
    title: string
    path: string
    status: string
    priority: string
    tasks: StoryTask[]
    taskError?: string
}
export type Cell = string | SubRow | Cell[]
export interface SubRow {
    [field: string]: Cell
}
export interface TableRow extends SubRow {
    _id: string
}
export interface Table {
    fieldKinds?: Record<string, 'text' | 'number' | 'boolean'>
    key: string
    title: string
    path: string
    revision: string
    rows: TableRow[]
}
export interface RowAddition {
    id: string
    copyFrom: string
}
export interface RowChanges {
    additions: RowAddition[]
    order?: string[]
    create?: Record<string, string>
    remove?: string
    replace?: boolean
}
export interface Edit {
    id: string
    field: string
    value: string
}
export interface Catalog {
    branch: string
    unity: string
    pages: Page[]
    art: Artwork[]
    stories: Story[]
    tables: Table[]
}
