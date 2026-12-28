import { readFile, readdir, stat } from 'node:fs/promises'
import { execFile } from 'node:child_process'
import { extname } from 'node:path'
import { promisify } from 'node:util'
import { documentRevision } from './documents.ts'
import { loadTables } from './tables.ts'
import { taskSections, type Artwork, type Page, type Catalog, type Story, type StoryTask } from '../shared/model.ts'

function readJsonTasks(body: string): Story['tasks'] {
    const pbi = JSON.parse(body)
    const legacy = pbi?.tasks === undefined
    const tasks = legacy ? pbi?.kickoff?.tasks ?? [] : pbi.tasks
    if (!Array.isArray(tasks)) throw new Error('tasks は配列で指定してください。')
    const ids = new Set<string>()
    return tasks.map((task, index) => {
        if (typeof task?.title !== 'string' || !task.title.trim() || typeof task.status !== 'string' || !task.status) {
            throw new Error(`タスク ${index + 1} の件名と状態を確認してください。`)
        }
        if (!legacy || task.id !== undefined) {
            if (typeof task.id !== 'string' || !/^\d{4}$/.test(task.id) || ids.has(task.id)) {
                throw new Error(`タスク ${index + 1} に一意の4桁の ID を指定してください。`)
            }
            ids.add(task.id)
        }
        const { id, title, status, section, supportSections = [] } = task
        const result: StoryTask = { id, title, status, done: status === 'done' }
        if (section === undefined && task.supportSections === undefined) return result
        if (!Array.isArray(supportSections)) throw new Error(`タスク ${id} の協力セクションは配列で指定してください。`)
        const sections = [section, ...supportSections]
        if (sections.some((key) => typeof key !== 'string' || !Object.hasOwn(taskSections, key))) {
            throw new Error(`タスク ${id} の担当セクションを確認してください。`)
        }
        if (new Set(sections).size !== sections.length) {
            throw new Error(`タスク ${id} の担当セクションが重複しています。`)
        }
        result.section = section
        if (supportSections.length) result.supportSections = supportSections
        return result
    })
}

export function readStories(pages: Page[], pbiFiles = new Map<string, string>()): Story[] {
    const stories: Story[] = []
    for (const page of pages) {
        const match = page.path.match(/^backlog\/sample-game\/pbi-(\d{4})-[^/]+\/README\.md$/i)
        if (!match) continue
        const metadata = (key: string) =>
            [
                ...page.body
                    .replaceAll('**', '')
                    .matchAll(new RegExp('^(?:[-*#|]+\\s*)?(?:' + key + ')\\s*[:：|]\\s*([^|\\n]+)', 'gmi')),
            ]
                .at(-1)?.[1]
                .trim()
        const story: Story = {
            id: match[1],
            title: page.title,
            path: page.path,
            status: metadata('状態|ステータス|status') || '未設定',
            priority: metadata('優先順位|優先度|priority') || '未設定',
            tasks: [],
        }
        const folder = page.path.slice(0, page.path.lastIndexOf('/') + 1)
        const body = pbiFiles.get(folder + 'pbi.json')
        if (body !== undefined) {
            try {
                story.tasks = readJsonTasks(body)
            } catch (error) {
                story.taskError =
                    error instanceof SyntaxError ? 'pbi.json の構文を確認してください。' : (error as Error).message
            }
        } else {
            const tasks = pages.find((p) => p.path === folder + 'tasks.md')
            story.tasks = [...(tasks?.body || '').matchAll(/^\s*[-*] \[([ xX])\]\s+(.+)$/gm)].map((m) => ({
                title: m[2],
                status: m[1] === ' ' ? 'todo' : 'done',
                done: m[1] !== ' ',
            }))
        }
        stories.push(story)
    }
    return stories
}

export async function catalog(root: string): Promise<Catalog> {
    const pages: Page[] = []
    const art: Artwork[] = []
    const pbiFiles = new Map<string, string>()
    async function walk(folder: string) {
        for (const file of await readdir(root + '/' + folder, { withFileTypes: true })) {
            if (file.name.startsWith('.') || file.isSymbolicLink()) continue
            const path = folder + '/' + file.name
            if (file.isDirectory()) {
                await walk(path)
                continue
            }
            if (!file.isFile()) continue
            const format = extname(path).slice(1).toLowerCase()
            const info = await stat(root + '/' + path)
            const modified = info.mtimeMs
            if (file.name === 'pbi.json' && path.startsWith('backlog/sample-game/')) {
                pbiFiles.set(path, await readFile(root + '/' + path, 'utf8'))
            } else if (format === 'md') {
                const body = await readFile(root + '/' + path, 'utf8')
                pages.push({
                    path,
                    modified,
                    body,
                    revision: documentRevision(body),
                    title: body.match(/^#\s+(.+)$/m)?.[1].trim() || file.name,
                })
            } else if (['png', 'webp', 'jpg', 'jpeg', 'tga', 'fbx', 'blend', 'gif'].includes(format)) {
                art.push({ path, modified, bytes: info.size, format, category: path.split('/')[2] })
            }
        }
    }
    await Promise.all(['docs', 'notes', 'art-source/sample-game', 'backlog'].map(walk))
    const { stdout } = await promisify(execFile)('git', ['branch', '--show-current'], {
        cwd: root,
        windowsHide: true,
    }).catch(() => ({ stdout: '' }))
    const version = await readFile(root + '/ProjectSettings/ProjectVersion.txt', 'utf8')
    pages.sort((a, b) => b.modified - a.modified || a.path.localeCompare(b.path))
    art.sort((a, b) => a.path.localeCompare(b.path))
    return {
        branch: stdout.trim(),
        unity: version.match(/m_EditorVersion: (.+)/)?.[1] || '',
        pages,
        art,
        stories: readStories(pages, pbiFiles),
        tables: await loadTables(root),
    }
}
