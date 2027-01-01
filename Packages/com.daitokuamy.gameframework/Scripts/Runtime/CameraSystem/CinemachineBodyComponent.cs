using System;
using System.Collections.Generic;
using GameFramework.ActorSystem;
using Unity.Cinemachine;
using UnityEngine;

namespace GameFramework.CameraSystem {
    /// <summary>
    /// Bodyに属するカメラの切り替えとCinemachineBrainの更新を行う
    /// </summary>
    public sealed class CinemachineBodyComponent : SerializedActorBodyComponent {
        /// <summary>
        /// Prefab上で指定するカメラの登録情報
        /// </summary>
        [Serializable]
        private struct CameraEntry {
            [SerializeField, Tooltip("カメラの登録キー")]
            private string _key;
            [SerializeField, Tooltip("キーに対応する仮想カメラ")]
            private CinemachineVirtualCameraBase _camera;

            /// <summary>カメラの登録キー</summary>
            public string Key => _key;
            /// <summary>キーに対応する仮想カメラ</summary>
            public CinemachineVirtualCameraBase Camera => _camera;
        }

        [SerializeField, Tooltip("出力カメラを制御するBrain")]
        private CinemachineBrain _brain;
        [SerializeField, Tooltip("切り替え対象のカメラ")]
        private CameraEntry[] _cameras = Array.Empty<CameraEntry>();
        [SerializeField, Tooltip("初期カメラのキー")]
        private string _defaultCameraKey;

        private readonly Dictionary<string, ICameraComponent> _components = new(StringComparer.Ordinal);
        private readonly List<ICameraComponent> _retiringCameras = new();

        private CinemachineBrain.UpdateMethods _originalUpdateMethod;
        private CinemachineBrain.BrainUpdateMethods _originalBlendUpdateMethod;
        private ICameraComponent _selectedCamera;
        private ICameraComponent _requestedCamera;
        private CinemachineBlendDefinition? _requestedBlend;
        private bool _initialized;

        /// <summary>映像を出力するUnity Camera</summary>
        public Camera OutputCamera => _brain.OutputCamera;
        /// <summary>最後に切り替えを要求したカメラのキー</summary>
        public string RequestedCameraKey { get; private set; }
        /// <summary>Brainがカメラをブレンド中か</summary>
        public bool IsBlending => _brain.IsBlending;

        /// <summary>
        /// 指定したキーに対応するカメラコンポーネントを取得する
        /// </summary>
        /// <typeparam name="T">取得するカメラコンポーネントの型</typeparam>
        /// <param name="key">カメラの登録キー</param>
        /// <param name="component">取得したコンポーネント。登録がないか型が一致しない場合は <c>null</c></param>
        /// <returns>指定した型のコンポーネントを取得できた場合は <c>true</c></returns>
        public bool TryGetCameraComponent<T>(string key, out T component) where T : class, ICameraComponent {
            component = key != null && _components.TryGetValue(key, out var camera) ? camera as T : null;
            return component != null;
        }

        /// <summary>
        /// 次の後更新で指定カメラに切り替える
        /// </summary>
        /// <param name="key">切り替え先カメラの登録キー</param>
        /// <param name="blend">遷移に使用するブレンド。<c>null</c> の場合はBrainの設定を使用</param>
        /// <returns>キーが登録されていれば <c>true</c>。未登録の場合は現在の要求を維持して <c>false</c></returns>
        public bool TrySwitchTo(string key, CinemachineBlendDefinition? blend = null) {
            if (!TryGetCameraComponent<ICameraComponent>(key, out var camera)) {
                return false;
            }

            _requestedCamera = camera;
            _requestedBlend = blend;
            RequestedCameraKey = key;
            return true;
        }

        /// <summary>
        /// 出力カメラのビューポートを設定する
        /// </summary>
        /// <param name="viewport">正規化された画面座標で指定したビューポート</param>
        public void SetViewport(Rect viewport) {
            OutputCamera.rect = viewport;
        }

        /// <summary>
        /// Brainと登録カメラに同じ出力チャンネルを設定する
        /// </summary>
        /// <param name="channel">Brainのフィルターと登録カメラの出力に設定するチャンネル</param>
        public void SetOutputChannel(OutputChannels channel) {
            foreach (var entry in _cameras) {
                entry.Camera.OutputChannel = channel;
            }

            _brain.ChannelMask = channel;
        }

        /// <inheritdoc/>
        protected override void InitializeInternal(IScope scope) {
            if (_brain == null || _brain.OutputCamera == null || !_brain.transform.IsChildOf(Body.Transform)) {
                throw new InvalidOperationException("CinemachineBodyComponent requires a Brain with an output camera.");
            }

            var cameras = new HashSet<CinemachineVirtualCameraBase>();
            var components = new Dictionary<string, ICameraComponent>(StringComparer.Ordinal);
            foreach (var entry in _cameras) {
                var camera = entry.Camera;
                if (string.IsNullOrWhiteSpace(entry.Key) || camera == null || camera.gameObject == Body.GameObject ||
                    !camera.transform.IsChildOf(Body.Transform) || _brain.transform.IsChildOf(camera.transform) ||
                    !cameras.Add(camera)) {
                    throw new InvalidOperationException($"Invalid CinemachineBodyComponent camera entry '{entry.Key}'.");
                }

                var component = camera.GetComponent<ICameraComponent>() ?? new DefaultCameraComponent(camera);
                if (!ReferenceEquals(component.BaseCamera, camera) || !components.TryAdd(entry.Key, component)) {
                    throw new InvalidOperationException($"Invalid CinemachineBodyComponent camera mapping '{entry.Key}'.");
                }
            }

            if (!components.ContainsKey(_defaultCameraKey ?? string.Empty)) {
                throw new InvalidOperationException("CinemachineBodyComponent requires a registered default camera.");
            }

            foreach (var camera in cameras) {
                foreach (var other in cameras) {
                    if (camera != other && camera.transform.IsChildOf(other.transform)) {
                        throw new InvalidOperationException("Registered cameras must use separate GameObject hierarchies.");
                    }
                }
            }

            foreach (var pair in components) {
                pair.Value.Initialize();
                _components.Add(pair.Key, pair.Value);
                pair.Value.Deactivate();
            }

            _originalUpdateMethod = _brain.UpdateMethod;
            _originalBlendUpdateMethod = _brain.BlendUpdateMethod;
            _brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;
            _brain.BlendUpdateMethod = CinemachineBrain.BrainUpdateMethods.LateUpdate;
            _initialized = true;
            TrySwitchTo(_defaultCameraKey);
        }

        /// <inheritdoc/>
        protected override void LateTickInternal(float deltaTime) {
            var blend = _requestedBlend;
            _requestedBlend = null;
            if (_requestedCamera != _selectedCamera) {
                if (_selectedCamera != null) {
                    _selectedCamera.ResetPriority();
                    _retiringCameras.Add(_selectedCamera);
                }

                _selectedCamera = _requestedCamera;
                _retiringCameras.Remove(_selectedCamera);
                _selectedCamera.SetPriority(int.MaxValue);
                _selectedCamera.Activate();
                ((CinemachineVirtualCameraBase)_selectedCamera.BaseCamera).Prioritize();
            }
            else {
                blend = null;
            }

            foreach (var component in _components.Values) {
                component.Update(deltaTime);
            }

            UpdateBrain(deltaTime, blend);
            for (var i = _retiringCameras.Count - 1; i >= 0; i--) {
                var camera = _retiringCameras[i];
                if (!_brain.IsLiveChild(camera.BaseCamera)) {
                    camera.Deactivate();
                    _retiringCameras.RemoveAt(i);
                }
            }
        }

        /// <inheritdoc/>
        protected override void DisposeInternal() {
            if (_initialized && _brain != null) {
                _brain.UpdateMethod = _originalUpdateMethod;
                _brain.BlendUpdateMethod = _originalBlendUpdateMethod;
            }

            _selectedCamera?.ResetPriority();
            _selectedCamera?.Deactivate();
            foreach (var camera in _retiringCameras) {
                camera.Deactivate();
            }

            foreach (var component in _components.Values) {
                component.Dispose();
            }

            _retiringCameras.Clear();
            _components.Clear();
            _selectedCamera = null;
            _requestedCamera = null;
            RequestedCameraKey = null;
        }

        /// <summary>
        /// 今回の更新にだけブレンド指定を適用し、Brainを手動更新する
        /// </summary>
        /// <param name="deltaTime">Bodyの時間スケールを反映した変位時間</param>
        /// <param name="blend">今回のブレンド。<c>null</c> の場合はBrainの設定を使用</param>
        private void UpdateBrain(float deltaTime, CinemachineBlendDefinition? blend) {
            if (!blend.HasValue) {
                _brain.ManualUpdate(Time.frameCount, deltaTime);
                return;
            }

            var defaultBlend = _brain.DefaultBlend;
            var customBlends = _brain.CustomBlends;
            try {
                _brain.DefaultBlend = blend.Value;
                _brain.CustomBlends = null;
                _brain.ManualUpdate(Time.frameCount, deltaTime);
            }
            finally {
                // 他の更新や次の遷移で元のBrain設定を使えるように復元する
                _brain.DefaultBlend = defaultBlend;
                _brain.CustomBlends = customBlends;
            }
        }
    }
}
