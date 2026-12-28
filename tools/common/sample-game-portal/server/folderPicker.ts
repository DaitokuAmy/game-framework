import { execFile } from 'node:child_process'
import { readdir, realpath, stat } from 'node:fs/promises'
import { dirname, isAbsolute, relative, resolve, sep } from 'node:path'
import { promisify } from 'node:util'

const windowsExplorer = `
$ErrorActionPreference = 'Stop'
Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class PortalExplorerWindow {
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern bool ShowWindowAsync(IntPtr hwnd, int command);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
}
"@
$folder = $env:SAMPLE_GAME_PICKER_START
$shell = New-Object -ComObject Shell.Application
$shell.Explore($folder)
$target = $folder.TrimEnd([char]92)
for ($attempt = 0; $attempt -lt 30; $attempt++) {
    foreach ($window in $shell.Windows()) {
        try {
            if ([IO.Path]::GetFileName($window.FullName) -ne 'explorer.exe') { continue }
            $windowPath = ([Uri]$window.LocationURL).LocalPath.TrimEnd([char]92)
            if ($windowPath -ne $target) { continue }
            $handle = [IntPtr]$window.HWND
            if ([PortalExplorerWindow]::IsIconic($handle)) {
                [void][PortalExplorerWindow]::ShowWindowAsync($handle, 9)
            }
            # Move it ahead of normal windows, then restore its normal z-order group.
            [void][PortalExplorerWindow]::SetWindowPos($handle, [IntPtr](-1), 0, 0, 0, 0, 0x13)
            [void][PortalExplorerWindow]::SetWindowPos($handle, [IntPtr](-2), 0, 0, 0, 0, 0x13)
            [void][PortalExplorerWindow]::SetForegroundWindow($handle)
            return
        } catch { continue }
    }
    Start-Sleep -Milliseconds 100
}
`

async function runWindows(script: string, folder: string, timeout: number) {
    const encoded = Buffer.from(script, 'utf16le').toString('base64')
    const args = ['-NoProfile', '-STA', '-EncodedCommand', encoded]
    return promisify(execFile)('powershell.exe', args, {
        env: { ...process.env, SAMPLE_GAME_PICKER_START: folder },
        windowsHide: true,
        timeout,
    })
}

export async function openAssetFolder(folder: string) {
    if (process.platform === 'win32') await runWindows(windowsExplorer, folder, 10000)
    else await promisify(execFile)(process.platform === 'darwin' ? 'open' : 'xdg-open', [folder], { timeout: 10000 })
}

function within(parent: string, path: string) {
    const rel = relative(parent, path)
    return rel !== '..' && !rel.startsWith('..' + sep) && !isAbsolute(rel)
}

async function folderStart(root: string, unity: boolean, currentPath: string) {
    const base = resolve(root, unity ? 'Assets' : 'art-source/sample-game')
    if ((await realpath(base)) !== base) throw new Error('成果物のルートフォルダを確認してください。')
    const current = resolve(root, currentPath)
    const info = within(base, current) ? await stat(current).catch(() => undefined) : undefined
    const candidate = info ? await realpath(info.isDirectory() ? current : dirname(current)).catch(() => base) : base
    const start = within(base, candidate) ? candidate : base
    return { base, start }
}

export async function listAssetFolders(root: string, unity: boolean, currentPath: string) {
    const { base, start } = await folderStart(root, unity, currentPath)
    const toRelative = (folder: string) => relative(root, folder).split(sep).join('/')
    const entries = await readdir(start, { withFileTypes: true })
    const folders = entries
        .filter((entry) => entry.isDirectory() && !entry.isSymbolicLink())
        .map((entry) => ({ name: entry.name, path: toRelative(resolve(start, entry.name)) }))
        .sort((a, b) => a.name.localeCompare(b.name, 'ja', { numeric: true }))
    const files = entries
        .filter((entry) => entry.isFile())
        .map((entry) => entry.name)
        .sort((a, b) => a.localeCompare(b, 'ja', { numeric: true }))
    return { path: toRelative(start), parent: start === base ? null : toRelative(dirname(start)), folders, files }
}
