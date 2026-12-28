import { useEffect, useRef, useState } from 'react'
import {
    AmbientLight,
    Box3,
    Color,
    DirectionalLight,
    Mesh,
    MeshStandardMaterial,
    MeshPhongMaterial,
    MeshLambertMaterial,
    PerspectiveCamera,
    Scene,
    Vector3,
    WebGLRenderer,
    LoadingManager,
    Texture,
    Material,
    TextureLoader,
} from 'three'
import { OrbitControls } from 'three/addons/controls/OrbitControls.js'
import { FBXLoader } from 'three/addons/loaders/FBXLoader.js'

import type { Artwork } from '../shared/model'
import { artUrl, filename } from './ui'

export default function Model({ item, textures }: { item: Artwork; textures: Artwork[] }) {
    const ref = useRef<HTMLDivElement>(null)
    const [status, set] = useState('モデルを読み込み中…')
    useEffect(() => {
        const container = ref.current!
        const request = new AbortController()
        const resources = new Set<{ dispose: () => void }>()
        const embeddedUrls = new Set<string>()
        let observer: ResizeObserver | undefined
        async function display() {
            const response = await fetch(artUrl(item), { signal: request.signal })
            if (!response.ok) throw new Error()
            const buffer = await response.arrayBuffer()
            if (request.signal.aborted) return
            const manager = new LoadingManager()
            manager.addHandler(/\.tga$/i, new TextureLoader(manager))
            const folder = item.path.slice(0, item.path.lastIndexOf('/') + 1)
            const local = textures.filter((texture) => texture.path.startsWith(folder))
            const stem = filename(item.path)
                .replace(/^mdl_/, 'tex_')
                .replace(/\.fbx$/i, '')
            const fallbackMaps: Record<string, string> = { basecolor: 'BM', normal: 'NM' }
            const missing = new Set<string>()

            manager.setURLModifier((url) => {
                if (url.startsWith('blob:')) embeddedUrls.add(url)
                if (/^(blob:|data:)/.test(url)) return url
                const reference = url.replaceAll('\\', '/')
                const resolved = new URL(reference, 'https://preview.local/' + folder)
                const relativePath =
                    resolved.origin === 'https://preview.local'
                        ? decodeURIComponent(resolved.pathname.slice(1))
                        : undefined
                const name = filename(reference).toLowerCase()
                const map = Object.keys(fallbackMaps).find((key) => name.includes(key))
                const texture =
                    textures.find((asset) => asset.path === relativePath) ??
                    local.find((asset) => filename(asset.path).toLowerCase() === name) ??
                    (map &&
                        local.find((asset) => filename(asset.path) === stem + '_body_' + fallbackMaps[map] + '.tga'))
                if (texture) return artUrl(texture)
                missing.add(name)
                return 'data:image/gif;base64,R0lGODlhAQABAIAAAP///wAAACH5BAEAAAAALAAAAAABAAEAAAICRAEAOw=='
            })
            const model = new FBXLoader(manager).parse(buffer, '')
            const previewMaterials = new Map<Material, Material>()
            model.traverse((node) => {
                if (!(node instanceof Mesh)) return
                resources.add(node.geometry)
                const materials: Material[] = Array.isArray(node.material) ? node.material : [node.material]
                const previews = materials.map((material) => {
                    resources.add(material)
                    for (const item of Object.values(material)) if (item instanceof Texture) resources.add(item)
                    const existing = previewMaterials.get(material)
                    if (existing) return existing
                    if (!(material instanceof MeshPhongMaterial || material instanceof MeshLambertMaterial))
                        return material
                    const preview = new MeshStandardMaterial({
                        map: material.map,
                        side: material.side,
                        roughness: 0.85,
                        color: material.map ? 0xffffff : material.color,
                    })
                    previewMaterials.set(material, preview)
                    resources.add(preview)
                    return preview
                })
                node.material = Array.isArray(node.material) ? previews : previews[0]
            })
            model.updateMatrixWorld(true)
            const box = new Box3().setFromObject(model, true)
            const size = box.getSize(new Vector3()).length()
            if (!size || !Number.isFinite(size)) throw new Error()
            const center = box.getCenter(new Vector3())
            const scene = new Scene()
            scene.background = new Color(0x20232a)
            const light = new DirectionalLight(0xffe5ce, 2.4)
            light.position.set(3, 5, 4)
            scene.add(model, light, new AmbientLight(0xe4ecff, 1.3))
            const renderer = new WebGLRenderer({ antialias: true })
            resources.add(renderer)
            renderer.setPixelRatio(Math.min(devicePixelRatio, 2))
            container.append(renderer.domElement)
            const camera = new PerspectiveCamera(38, 1, size / 1000, size * 100)
            camera.position.set(0.55, 0.3, 1.5).multiplyScalar(size).add(center)
            const controls = new OrbitControls(camera, renderer.domElement)
            controls.target.copy(center)
            controls.update()
            resources.add(controls)
            const draw = () => renderer.render(scene, camera)
            controls.addEventListener('change', draw)
            observer = new ResizeObserver(() => {
                const { clientWidth: w, clientHeight: h } = container
                if (!w || !h) return
                camera.aspect = w / h
                camera.updateProjectionMatrix()
                renderer.setSize(w, h)
                draw()
            })
            observer.observe(container)
            const updateStatus = () => {
                if (request.signal.aborted) return
                draw()
                set('ドラッグで回転 · ホイールで拡大縮小' + (missing.size ? ' · 一部のテクスチャを読み込めません' : ''))
            }
            manager.onLoad = updateStatus
            manager.onError = (url) => missing.add(url)
            set('ドラッグで回転 · ホイールで拡大縮小')
        }
        display().catch(() => {
            if (!request.signal.aborted) set('モデルを表示できません。WebGL とファイル形式を確認してください。')
        })
        return () => {
            request.abort()
            observer?.disconnect()
            for (const url of embeddedUrls) URL.revokeObjectURL(url)
            for (const resource of resources) resource.dispose()
            container.replaceChildren()
        }
    }, [item, textures])
    return (
        <>
            <div className="model" ref={ref} />
            <small className="instruction">{status}</small>
        </>
    )
}
