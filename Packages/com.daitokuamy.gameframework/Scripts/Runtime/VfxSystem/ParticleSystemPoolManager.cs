using System.Collections.Generic;
using GameFramework.Pooling;
using UnityEngine;

namespace GameFramework.VfxSystem {
    /// <summary>
    /// 配置用 ParticleSystem の再生要求と Prefab ごとのプールを所有する
    /// </summary>
    [AddComponentMenu("")]
    internal sealed class ParticleSystemPoolManager : MonoBehaviour {
        /// <summary>Prefab ごとに保持する返却済みインスタンスの上限</summary>
        private const int PoolCapacity = 32;
        /// <summary>同じ Prefab の Renderer Bounds を計測する間隔（秒）</summary>
        private const double BoundsSampleInterval = 0.1;

        /// <summary>
        /// 同じ Prefab の配置で共有する可視判定の状態
        /// </summary>
        private sealed class PrefabState {
            /// <summary>Prefab の粒子 Renderer のレイヤーマスク</summary>
            public int LayerMask { get; }
            /// <summary>計測済みの Prefab ローカル Bounds</summary>
            public Bounds CullingBounds { get; set; } = ParticleSystemPlayback.DefaultCullingBounds;
            /// <summary>次回の Bounds を計測できる時刻</summary>
            public double NextBoundsSampleTime { get; set; }

            /// <summary>
            /// Prefab の可視判定状態を初期化する
            /// </summary>
            /// <param name="layerMask">Prefab の粒子 Renderer のレイヤーマスク</param>
            public PrefabState(int layerMask) {
                LayerMask = layerMask;
            }
        }

        /// <summary>
        /// 一つの Player の再生要求と貸出状態
        /// </summary>
        private sealed class Playback {
            private bool _useUnscaledTime;
            private double _clockAnchor;
            private double _elapsedAtAnchor;

            /// <summary>配置元の Player</summary>
            public AutoPooledParticleSystem Player { get; private set; }
            /// <summary>要求時の Prefab</summary>
            public ParticleSystem Prefab { get; private set; }
            /// <summary>同じ Prefab の配置と共有する可視判定状態</summary>
            public PrefabState PrefabState { get; private set; }
            /// <summary>可視判定の配列位置</summary>
            public int Index { get; set; }
            /// <summary>貸出中のインスタンス</summary>
            public ParticleSystemInstance Instance { get; set; }
            /// <summary>貸出後に配置位置を保っており、範囲を計測できるか</summary>
            public bool CanMeasureBounds { get; set; }
            /// <summary>最後に画面内で確認した実時間</summary>
            public double LastVisibleTime { get; set; }
            /// <summary>現在適用されている速度倍率</summary>
            public float Speed { get; private set; }
            /// <summary>Prefab 既定の速度を基準にした経過時間</summary>
            public double Elapsed => _elapsedAtAnchor + (Clock - _clockAnchor) * Speed;
            /// <summary>ルート ParticleSystem が使用する時刻</summary>
            private double Clock => _useUnscaledTime ? Time.unscaledTimeAsDouble : Time.timeAsDouble;

            /// <summary>
            /// 貸出待機状態で再生要求を登録する
            /// </summary>
            /// <param name="player">再生を要求した Player</param>
            /// <param name="prefabState">Prefab の共有可視判定状態</param>
            /// <param name="index">可視判定の配列位置</param>
            public void Initialize(AutoPooledParticleSystem player, PrefabState prefabState, int index) {
                Player = player;
                Prefab = player.Prefab;
                PrefabState = prefabState;
                Index = index;
                CanMeasureBounds = false;
                LastVisibleTime = 0.0;
                _useUnscaledTime = Prefab.main.useUnscaledTime;
                _clockAnchor = Clock;
                _elapsedAtAnchor = 0.0;
                Speed = Player.PlaybackSpeed;
            }

            /// <summary>
            /// 再生要求の返却時に配置と Prefab への参照を解放する
            /// </summary>
            public void Clear() {
                Player = null;
                Prefab = null;
                PrefabState = null;
                Instance = null;
            }

            /// <summary>
            /// 変更直前までの再生位置を記録し、新しい速度を適用する
            /// </summary>
            public void UpdateSpeed() {
                var speed = Player.PlaybackSpeed;
                if (Speed == speed) {
                    return;
                }

                _elapsedAtAnchor = Elapsed;
                _clockAnchor = Clock;
                Speed = speed;
                Instance?.ApplySpeed(speed);
            }
        }

        private readonly ParticleSystemVisibility _culling = new();
        private readonly ObjectPool<Playback> _playbackPool = new(() => new Playback(), actionOnRelease: playback => playback.Clear());
        private readonly List<Playback> _playbacks = new();
        private readonly Dictionary<AutoPooledParticleSystem, Playback> _playbacksByPlayer = new();
        private readonly Dictionary<ParticleSystem, PrefabState> _statesByPrefab = new();

        private KeyedObjectPool<ParticleSystem, ParticleSystemInstance> _instancePool;

        /// <summary>
        /// Prefab ごとのプールを準備する
        /// </summary>
        private void Awake() {
            _instancePool = new KeyedObjectPool<ParticleSystem, ParticleSystemInstance>(prefab =>
                new ObjectPool<ParticleSystemInstance, ParticleSystem>(
                    prefab,
                    CreateInstance,
                    actionOnRelease: (_, instance) => {
                        if (instance.Root != null) {
                            instance.Clear();
                            instance.Root.gameObject.SetActive(false);
                        }
                    },
                    actionOnDestroy: (_, instance) => {
                        if (instance.Root != null) {
                            Destroy(instance.Root.gameObject);
                        }
                    },
                    maxSize: PoolCapacity));
        }

        /// <summary>
        /// 更新登録、可視判定、プールの順に解放する
        /// </summary>
        private void OnDestroy() {
            ParticleSystemPlayback.Detach(this);
            _culling.Dispose();
            _playbacks.Clear();
            _playbacksByPlayer.Clear();
            _playbackPool.Dispose();
            _instancePool.Dispose();
        }

        /// <summary>
        /// Prefab の現在の貸出判定範囲を返す
        /// </summary>
        /// <param name="prefab">参照する ParticleSystem Prefab</param>
        internal Bounds GetCullingBounds(ParticleSystem prefab) {
            return _statesByPrefab.TryGetValue(prefab, out var state) ? state.CullingBounds : ParticleSystemPlayback.DefaultCullingBounds;
        }

        /// <summary>
        /// Player の再生を先頭から要求する
        /// </summary>
        /// <param name="player">再生を要求する Player</param>
        internal void Play(AutoPooledParticleSystem player) {
            var prefab = player.Prefab;
            if (!_statesByPrefab.TryGetValue(prefab, out var prefabState)) {
                if (!ParticleSystemInstance.HasSupportedComponents(prefab.gameObject)) {
                    Debug.LogWarning("A pooled ParticleSystem prefab must contain only transforms and particle systems.", player);
                    return;
                }

                var layerMask = 0;
                foreach (var renderer in prefab.GetComponentsInChildren<ParticleSystemRenderer>(true)) {
                    layerMask |= 1 << renderer.gameObject.layer;
                }

                prefabState = new PrefabState(layerMask);
                _statesByPrefab.Add(prefab, prefabState);
            }

            Stop(player);
            var playback = _playbackPool.Get();
            playback.Initialize(player, prefabState, _playbacks.Count);
            _playbacks.Add(playback);
            _playbacksByPlayer.Add(player, playback);
            _culling.AddSphere();
            _culling.UpdateSphere(playback.Index, player, prefabState.CullingBounds);
        }

        /// <summary>
        /// 再生要求を解除する
        /// </summary>
        /// <param name="player">停止する Player</param>
        internal void Stop(AutoPooledParticleSystem player) {
            if (_playbacksByPlayer.TryGetValue(player, out var playback)) {
                RemovePlayback(playback);
            }
        }

        /// <summary>
        /// 再生位置の追跡と貸出中の粒子に速度を適用する
        /// </summary>
        /// <param name="player">速度を変更した Player</param>
        internal void UpdateSpeed(AutoPooledParticleSystem player) {
            if (_playbacksByPlayer.TryGetValue(player, out var playback)) {
                playback.UpdateSpeed();
            }
        }

        /// <summary>
        /// 可視状態と貸出中の粒子を Shuriken の更新前に処理する
        /// </summary>
        internal void UpdateParticles() {
            _culling.UpdateCameras();
            for (var i = _playbacks.Count - 1; i >= 0; i--) {
                UpdatePlayback(_playbacks[i]);
            }
        }

        /// <summary>
        /// インスタンスを最終的な親の下に生成する
        /// </summary>
        /// <param name="prefab">生成元の ParticleSystem Prefab</param>
        private ParticleSystemInstance CreateInstance(ParticleSystem prefab) {
            var instance = new ParticleSystemInstance(Instantiate(prefab, transform));
            instance.Clear();
            instance.Root.gameObject.SetActive(false);
            return instance;
        }

        /// <summary>
        /// 配置と粒子の可視状態から貸出、継続、返却を決める
        /// </summary>
        /// <param name="playback">更新する再生要求</param>
        private void UpdatePlayback(Playback playback) {
            var player = playback.Player;
            if (player == null || !player.isActiveAndEnabled) {
                RemovePlayback(playback);
                return;
            }

            var prefabState = playback.PrefabState;
            _culling.UpdateSphere(playback.Index, player, prefabState.CullingBounds);
            playback.UpdateSpeed();
            var sourceVisible = _culling.IsSourceVisible(playback.Index, prefabState.LayerMask);
            if (playback.Instance == null) {
                if (sourceVisible) {
                    RentInstance(playback);
                }

                return;
            }

            var instance = playback.Instance;
            if (!instance.Root.IsAlive(true)) {
                RemovePlayback(playback);
                return;
            }

            if (instance.SyncTransform(player.transform)) {
                // 移動で残った World Space 粒子や Trail を次回の貸出範囲に含めない。
                playback.CanMeasureBounds = false;
            }

            var now = Time.unscaledTimeAsDouble;
            if (playback.CanMeasureBounds && now >= prefabState.NextBoundsSampleTime) {
                prefabState.NextBoundsSampleTime = now + BoundsSampleInterval;
                var bounds = prefabState.CullingBounds;
                if (instance.TryMeasureBounds(ref bounds)) {
                    prefabState.CullingBounds = bounds;
                }
            }

            if (sourceVisible || _culling.AreParticlesInView(instance, player.ReleasePadding)) {
                playback.LastVisibleTime = now;
            }
            else if (now - playback.LastVisibleTime >= player.ReleaseDelay) {
                ReturnInstance(playback);
            }
        }

        /// <summary>
        /// 配置位置でプールからのインスタンスを再生する
        /// </summary>
        /// <param name="playback">再生要求</param>
        private void RentInstance(Playback playback) {
            var instance = _instancePool.Get(playback.Prefab);
            playback.Instance = instance;
            playback.CanMeasureBounds = true;
            playback.LastVisibleTime = Time.unscaledTimeAsDouble;
            instance.SyncTransform(playback.Player.transform);
            instance.Root.gameObject.SetActive(true);
            if (playback.Player.Resume == AutoPooledParticleSystem.ResumeMode.CatchUp) {
                var elapsed = Mathf.Min((float)playback.Elapsed, playback.Player.MaxCatchUpTime);
                if (elapsed > 0.0f) {
                    instance.ApplySpeed(1.0f);
                    instance.Root.Simulate(elapsed, true, true, true);
                    if (!instance.Root.IsAlive(true)) {
                        RemovePlayback(playback);
                        return;
                    }
                }
            }

            instance.ApplySpeed(playback.Speed);
            instance.Root.Play(true);
        }

        /// <summary>
        /// 貸出中のインスタンスを返却して再進入を待つ
        /// </summary>
        /// <param name="playback">返却する再生要求</param>
        private void ReturnInstance(Playback playback) {
            if (playback.Instance != null) {
                _instancePool.Release(playback.Prefab, playback.Instance);
                playback.Instance = null;
            }
        }

        /// <summary>
        /// 再生要求と可視判定の登録を解除してからインスタンスを返却する
        /// </summary>
        /// <param name="playback">解除する再生要求</param>
        private void RemovePlayback(Playback playback) {
            var index = playback.Index;
            var lastIndex = _playbacks.Count - 1;
            var last = _playbacks[lastIndex];
            _playbacks[index] = last;
            last.Index = index;
            _playbacks.RemoveAt(lastIndex);
            _playbacksByPlayer.Remove(playback.Player);
            _culling.RemoveSphere(index);
            ReturnInstance(playback);
            _playbackPool.Release(playback);
        }
    }
}
