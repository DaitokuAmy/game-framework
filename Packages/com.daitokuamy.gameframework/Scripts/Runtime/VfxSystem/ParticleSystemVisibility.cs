using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameFramework.VfxSystem {
    /// <summary>
    /// 描画カメラごとに配置範囲の CullingGroup と粒子の返却判定を管理する
    /// </summary>
    internal sealed class ParticleSystemVisibility : IDisposable {
        /// <summary>
        /// 一台のカメラの可視状態と描画範囲
        /// </summary>
        private sealed class CameraCulling : IDisposable {
            private readonly Plane[] _planes = new Plane[6];

            private int _planeFrame = -1;

            /// <summary>描画カメラ</summary>
            public Camera Camera { get; }
            /// <summary>配置範囲の可視判定</summary>
            public CullingGroup Group { get; }
            /// <summary>対象カメラを検出したフレーム</summary>
            public int SeenFrame { get; set; }

            /// <summary>
            /// カメラの CullingGroup を作成する
            /// </summary>
            /// <param name="camera">描画カメラ</param>
            public CameraCulling(Camera camera) {
                Camera = camera;
                Group = new CullingGroup { targetCamera = camera };
            }

            /// <summary>
            /// 返却判定で使う視錐台をフレームごとに一度取得する
            /// </summary>
            public Plane[] GetPlanes() {
                if (_planeFrame != Time.frameCount) {
                    GeometryUtility.CalculateFrustumPlanes(Camera, _planes);
                    _planeFrame = Time.frameCount;
                }

                return _planes;
            }

            /// <inheritdoc/>
            public void Dispose() {
                Group.Dispose();
            }
        }

        private readonly List<CameraCulling> _cameras = new();

        private Camera[] _discoveredCameras = new Camera[4];
        private BoundingSphere[] _spheres = new BoundingSphere[16];
        private int _sphereCount;

        /// <summary>
        /// カメラの登録を更新し、対象外になった CullingGroup を解放する
        /// </summary>
        internal void UpdateCameras() {
            if (_sphereCount == 0) {
                Dispose();
                return;
            }

            var cameraCount = Camera.allCamerasCount;
            if (_discoveredCameras.Length < cameraCount) {
                Array.Resize(ref _discoveredCameras, Mathf.NextPowerOfTwo(cameraCount));
            }

            cameraCount = Camera.GetAllCameras(_discoveredCameras);
            for (var i = 0; i < cameraCount; i++) {
                var camera = _discoveredCameras[i];
                if (camera != null && camera.isActiveAndEnabled && camera.cameraType == CameraType.Game &&
                    !ParticleSystemPlayback.IsCameraExcludedFromCulling(camera)) {
                    RegisterCamera(camera);
                }
            }

            for (var i = _cameras.Count - 1; i >= 0; i--) {
                if (_cameras[i].SeenFrame != Time.frameCount) {
                    _cameras[i].Dispose();
                    _cameras.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Player の可視判定用の球を末尾に登録する
        /// </summary>
        internal void AddSphere() {
            if (_sphereCount == _spheres.Length) {
                Array.Resize(ref _spheres, _spheres.Length * 2);
                foreach (var camera in _cameras) {
                    camera.Group.SetBoundingSpheres(_spheres);
                }
            }

            _sphereCount++;
            foreach (var camera in _cameras) {
                camera.Group.SetBoundingSphereCount(_sphereCount);
            }
        }

        /// <summary>
        /// 末尾の球を移動して指定した球を解除する
        /// </summary>
        /// <param name="index">解除する球の位置</param>
        internal void RemoveSphere(int index) {
            foreach (var camera in _cameras) {
                camera.Group.EraseSwapBack(index);
            }

            CullingGroup.EraseSwapBack(index, _spheres, ref _sphereCount);
        }

        /// <summary>
        /// Player のローカル Bounds をワールド空間で覆う球に更新する
        /// </summary>
        /// <param name="index">登録した球の位置</param>
        /// <param name="player">配置情報を持つ Player</param>
        /// <param name="bounds">Prefab のローカル空間で共有する貸出判定範囲</param>
        internal void UpdateSphere(int index, AutoPooledParticleSystem player, Bounds bounds) {
            var source = player.transform;
            var extents = bounds.extents;
            var x = source.TransformVector(new Vector3(extents.x, 0.0f, 0.0f));
            var y = source.TransformVector(new Vector3(0.0f, extents.y, 0.0f));
            var z = source.TransformVector(new Vector3(0.0f, 0.0f, extents.z));
            var radiusSquared = Mathf.Max(
                Mathf.Max((x + y + z).sqrMagnitude, (x + y - z).sqrMagnitude),
                Mathf.Max((x - y + z).sqrMagnitude, (-x + y + z).sqrMagnitude));
            var center = source.TransformPoint(bounds.center + player.CullingCenterOffset);
            _spheres[index] = new BoundingSphere(center, Mathf.Sqrt(radiusSquared));
        }

        /// <summary>
        /// 配置範囲が対象カメラのいずれかで可視かを調べる
        /// </summary>
        /// <param name="index">配置範囲の球の位置</param>
        /// <param name="layerMask">Prefab の粒子 Renderer のレイヤーマスク</param>
        internal bool IsSourceVisible(int index, int layerMask) {
            foreach (var camera in _cameras) {
                if ((camera.Camera.cullingMask & layerMask) != 0 && camera.Group.IsVisible(index)) {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 画面内に残る粒子の Renderer を調べる
        /// </summary>
        /// <param name="instance">貸出中のインスタンス</param>
        /// <param name="padding">ワールド Bounds の片側に加える余白</param>
        internal bool AreParticlesInView(ParticleSystemInstance instance, float padding) {
            foreach (var renderer in instance.Renderers) {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) {
                    continue;
                }

                var bounds = renderer.bounds;
                bounds.Expand(2.0f * padding);
                var layerMask = 1 << renderer.gameObject.layer;
                foreach (var camera in _cameras) {
                    if ((camera.Camera.cullingMask & layerMask) != 0 &&
                        GeometryUtility.TestPlanesAABB(camera.GetPlanes(), bounds)) {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <inheritdoc/>
        public void Dispose() {
            foreach (var camera in _cameras) {
                camera.Dispose();
            }

            _cameras.Clear();
        }

        /// <summary>
        /// カメラの CullingGroup を再利用するか新規登録する
        /// </summary>
        /// <param name="camera">今回検出したカメラ</param>
        private void RegisterCamera(Camera camera) {
            foreach (var entry in _cameras) {
                if (entry.Camera == camera) {
                    entry.SeenFrame = Time.frameCount;
                    return;
                }
            }

            var culling = new CameraCulling(camera) { SeenFrame = Time.frameCount };
            culling.Group.SetBoundingSpheres(_spheres);
            culling.Group.SetBoundingSphereCount(_sphereCount);
            _cameras.Add(culling);
        }
    }
}
