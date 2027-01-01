import { open, readFile, realpath, mkdir, rename, writeFile, unlink } from 'node:fs/promises'
import { randomUUID, createHash } from 'node:crypto'
import { dirname, resolve } from 'node:path'
import type { Page, Attachment } from '../shared/model.ts'

export interface DocumentChange {
    path: string
    revision: string
    body: string
    attachments: Attachment[]
}

export function documentRevision(body: string) {
    return createHash('sha256').update(body).digest('hex')
}

function decodeImage(image: Attachment) {
    const match = /^img\/[a-f0-9-]{36}\.(png|jpg|webp|gif)$/.exec(image.path)
    if (!match || typeof image.data !== 'string') return
    const bytes = Buffer.from(image.data, 'base64')
    const header = bytes.toString('hex', 0, 12)
    const valid =
        match[1] === 'png'
            ? header.startsWith('89504e470d0a1a0a')
            : match[1] === 'jpg'
              ? header.startsWith('ffd8ff')
              : match[1] === 'gif'
                ? header.startsWith('47494638')
                : header.startsWith('52494646') && header.endsWith('57454250')
    if (valid && bytes.length <= 12 * 1024 * 1024) return bytes
}

export async function saveDocument(root: string, page: Page, change: DocumentChange) {
    if (!/^(docs|notes)\//.test(page.path) || !page.path.endsWith('.md')) return '編集対象外の文書です'
    if (typeof change.body !== 'string' || !Array.isArray(change.attachments) || change.body.includes('\0'))
        return '文書の形式を確認してください'
    const file = resolve(root, page.path)
    const directory = dirname(file)
    const imageDir = resolve(directory, 'img')
    if ((await realpath(file)) !== file) return 'リンク先には保存できません'
    const original = await readFile(file, 'utf8')
    const conflict = '別の変更があります。編集内容をコピーしてから再読み込みしてください'
    if (documentRevision(original) !== change.revision) return conflict
    const attachments = new Map<string, Buffer>()
    for (const image of change.attachments) {
        if (!image || typeof image.path !== 'string') return '画像のパスが不正です'
        if (!change.body.includes('(' + image.path + ')')) continue
        const bytes = decodeImage(image)
        if (!bytes) return '画像は PNG・JPEG・WebP・GIF のいずれかで 1 枚 12 MB 以内にしてください'
        attachments.set(resolve(directory, image.path), bytes)
    }
    if (attachments.size) {
        await mkdir(imageDir, { recursive: true })
        if ((await realpath(imageDir)) !== imageDir) return '画像フォルダのリンク先には保存できません'
    }
    const newline = original.includes('\r\n') ? '\r\n' : '\n'
    const next = change.body.replace(/^\uFEFF/, '').replace(/\r?\n/g, newline)
    const temp = file + '.' + randomUUID() + '~'
    const pending: string[] = []
    try {
        await writeFile(temp, next, { flag: 'wx', encoding: 'utf8' })
        for (const [path, bytes] of attachments) {
            const output = await open(path, 'wx')
            pending.push(path)
            try {
                await output.writeFile(bytes)
            } finally {
                await output.close()
            }
        }
        if ((await readFile(file, 'utf8')) !== original) return conflict
        await rename(temp, file)
        pending.length = 0
        return ''
    } finally {
        await Promise.all([temp, ...pending].map(removeTemp))
    }
}

async function removeTemp(file: string) {
    await unlink(file).catch((error) => {
        if (error.code !== 'ENOENT') throw error
    })
}
