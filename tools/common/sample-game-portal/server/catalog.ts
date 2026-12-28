import { readFile, readdir, stat } from 'node:fs/promises'
import { execFile } from 'node:child_process'
import { extname } from 'node:path'
import { promisify } from 'node:util'
import { documentRevision } from './documents.ts'
import { loadTables } from './tables.ts'
import type { Artwork, Page, Catalog, Story } from '../shared/model.ts'

export function readStories(pages: Page[]): Story[] {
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
        const tasks = pages.find((p) => p.path === page.path.replace(/README\.md$/i, 'tasks.md'))
        stories.push({
            id: match[1],
            title: page.title,
            path: page.path,
            status: metadata('状態|ステータス|status') || '未設定',
            priority: metadata('優先順位|優先度|priority') || '未設定',
            tasks: [...(tasks?.body || '').matchAll(/^\s*[-*] \[([ xX])\]\s+(.+)$/gm)].map((m) => ({
                title: m[2],
                done: m[1] !== ' ',
            })),
        })
    }
    return stories
}

export async function catalog(root: string): Promise<Catalog> {
    const pages: Page[] = []
    const art: Artwork[] = []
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
            if (format === 'md') {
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
        stories: readStories(pages),
        tables: await loadTables(root),
    }
}
