using System.Collections.Generic;
using GameFramework.Pooling;
using UnityEngine;

namespace GameFramework.VfxSystem {
    /// <summary>
    /// 配置用 ParticleSystem の再生要求とタグごとのプールを所有する
    /// </summary>
    [AddComponentMenu("")]
    internal sealed class ParticleSystemPoolManager : MonoBehaviour {
        /// <summary>各タグで Prefab ごとに保持する返却済みインスタンスの上限</summary>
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
        /// タグ単位のインスタンスプールと可視判定キャッシュを所有する
        /// </summary>
        private sealed class TagPool : System.IDisposable {
            private readonly Transform _parent;
            private readonly KeyedObjectPool<ParticleSystem, ParticleSystemInstance> _instances;

            private Transform _root;

            /// <summary>このプールのタグ</summary>
            public string Tag { get; }
            /// <summary>このプール内で Prefab ごとに共有する可視判定状態</summary>
            public Dictionary<ParticleSystem, PrefabState> StatesByPrefab { get; } = new();
            /// <summary>返却待ちのインスタンスの件数</summary>
            public int ActiveCount { get; private set; }
            /// <summary>キャッシュ削除後に貸出を終了したか</summary>
            public bool IsRetired { get; private set; }

            /// <summary>
            /// 指定タグの Prefab 別インスタンスプールを準備する
            /// </summary>
            /// <param name="parent">タグの Root を配置する Transform</param>
            /// <param name="tag">タグ。デフォルトは空文字</param>
            public TagPool(Transform parent, string tag) {
                _parent = parent;
                Tag = tag;
                _instances = new KeyedObjectPool<ParticleSystem, ParticleSystemInstance>(prefab =>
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
            /// このタグのプールからインスタンスを貸し出す
            /// </summary>
            /// <param name="prefab">再生する Prefab</param>
            public ParticleSystemInstance Rent(ParticleSystem prefab) {
                var instance = _instances.Get(prefab);
                ActiveCount++;
                return instance;
            }

            /// <summary>
            /// インスタンスを元のプールに返却する
            /// </summary>
            /// <param name="prefab">貸出元の Prefab</param>
            /// <param name="instance">返却するインスタンス</param>
            public void Return(ParticleSystem prefab, ParticleSystemInstance instance) {
                _instances.Release(prefab, instance);
                ActiveCount--;
            }

            /// <summary>
            /// キャッシュを消去し、貸出中のインスタンスを返却時に破棄する
            /// </summary>
            public void Retire() {
                IsRetired = true;
                StatesByPrefab.Clear();
                _instances.SetPoolingEnabled(false, clearInactive: true);
            }

            /// <inheritdoc/>
            public void Dispose() {
                _instances.Dispose();
                StatesByPrefab.Clear();
                if (_root != null) {
                    Destroy(_root.gameObject);
                }
            }

            /// <summary>
            /// 初回貸出時にタグの Root を作成し、その下にインスタンスを生成する
            /// </summary>
            /// <param name="prefab">生成元の ParticleSystem Prefab</param>
            private ParticleSystemInstance CreateInstance(ParticleSystem prefab) {
                if (_root == null) {
                    _root = new GameObject(Tag.Length == 0 ? "Default Pool" : $"Pool: {Tag}").transform;
                    _root.SetParent(_parent, false);
                }

                var instance = new ParticleSystemInstance(Instantiate(prefab, _root));
                instance.Clear();
                instance.Root.gameObject.SetActive(false);
                return instance;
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
            /// <summary>要求時のタグに対応する貸出元</summary>
            public TagPool Pool { get; set; }
            /// <summary>同じ Prefab の配置と共有する可視判定状態</summary>
            public PrefabState PrefabState { get; set; }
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
            /// <param name="pool">要求時のタグに対応する貸出元</param>
            /// <param name="prefabState">Prefab の共有可視判定状態</param>
            /// <param name="index">可視判定の配列位置</param>
            public void Initialize(AutoPooledParticleSystem player, TagPool pool, PrefabState prefabState, int index) {
                Player = player;
                Prefab = player.Prefab;
                Pool = pool;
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
                Pool = null;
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
        private readonly Dictionary<string, TagPool> _poolsByTag = new(System.StringComparer.Ordinal);
        private readonly HashSet<TagPool> _retiredPools = new();

        /// <summary>
        /// 更新登録、可視判定、プールの順に解放する
        /// </summary>
        private void OnDestroy() {
            ParticleSystemPlayback.Detach(this);
            _culling.Dispose();
            _playbacks.Clear();
            _playbacksByPlayer.Clear();
            _playbackPool.Dispose();
            foreach (var pool in _poolsByTag.Values) {
                pool.Dispose();
            }

            foreach (var pool in _retiredPools) {
                pool.Dispose();
            }

            _poolsByTag.Clear();
            _retiredPools.Clear();
        }

        /// <summary>
        /// Prefab の現在の貸出判定範囲を返す
        /// </summary>
        /// <param name="prefab">参照する ParticleSystem Prefab</param>
        /// <param name="poolTag">対象プールのタグ</param>
        internal Bounds GetCullingBounds(ParticleSystem prefab, string poolTag) {
            return _poolsByTag.TryGetValue(poolTag, out var pool) && pool.StatesByPrefab.TryGetValue(prefab, out var state)
                ? state.CullingBounds
                : ParticleSystemPlayback.DefaultCullingBounds;
        }

        /// <summary>
        /// 指定されたタグのプールを貸出対象から外してキャッシュを解放する
        /// </summary>
        /// <param name="poolTag">対象プールのタグ</param>
        internal void ClearCache(string poolTag) {
            if (_poolsByTag.Remove(poolTag, out var pool)) {
                RetirePool(pool);
            }
        }

        /// <summary>
        /// 登録済みの全タグのプールを貸出対象から外してキャッシュを解放する
        /// </summary>
        internal void ClearAllCaches() {
            foreach (var pool in _poolsByTag.Values) {
                RetirePool(pool);
            }

            _poolsByTag.Clear();
        }

        /// <summary>
        /// Player の再生を先頭から要求する
        /// </summary>
        /// <param name="player">再生を要求する Player</param>
        internal void Play(AutoPooledParticleSystem player) {
            var prefab = player.Prefab;
            var pool = GetPool(player.PoolTag);
            if (!pool.StatesByPrefab.TryGetValue(prefab, out var prefabState)) {
                if (!ParticleSystemInstance.HasSupportedComponents(prefab.gameObject)) {
                    Debug.LogWarning("A pooled ParticleSystem prefab must contain only transforms and particle systems.", player);
                    return;
                }

                prefabState = GetPrefabState(pool, prefab);
            }

            Stop(player);
            var playback = _playbackPool.Get();
            playback.Initialize(player, pool, prefabState, _playbacks.Count);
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
        /// タグの貸出元を取得し、なければ用意する
        /// </summary>
        /// <param name="poolTag">対象プールのタグ</param>
        private TagPool GetPool(string poolTag) {
            if (!_poolsByTag.TryGetValue(poolTag, out var pool)) {
                pool = new TagPool(transform, poolTag);
                _poolsByTag.Add(poolTag, pool);
            }

            return pool;
        }

        /// <summary>
        /// タグ内で共有する Prefab の可視判定状態を取得する
        /// </summary>
        /// <param name="pool">貸出元のプール</param>
        /// <param name="prefab">参照する ParticleSystem Prefab</param>
        private PrefabState GetPrefabState(TagPool pool, ParticleSystem prefab) {
            if (!pool.StatesByPrefab.TryGetValue(prefab, out var state)) {
                var layerMask = 0;
                foreach (var renderer in prefab.GetComponentsInChildren<ParticleSystemRenderer>(true)) {
                    layerMask |= 1 << renderer.gameObject.layer;
                }

                state = new PrefabState(layerMask);
                pool.StatesByPrefab.Add(prefab, state);
            }

            return state;
        }

        /// <summary>
        /// 返却済みのキャッシュを解放し、貸出中のインスタンスがあれば返却を待つ
        /// </summary>
        /// <param name="pool">貸出対象から外したプール</param>
        private void RetirePool(TagPool pool) {
            pool.Retire();
            if (pool.ActiveCount == 0) {
                pool.Dispose();
            }
            else {
                _retiredPools.Add(pool);
            }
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
            var cullingBounds = playback.Pool.IsRetired && playback.Instance == null
                ? ParticleSystemPlayback.DefaultCullingBounds
                : prefabState.CullingBounds;
            _culling.UpdateSphere(playback.Index, player, cullingBounds);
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
            if (playback.Pool.IsRetired) {
                playback.Pool = GetPool(playback.Pool.Tag);
                playback.PrefabState = GetPrefabState(playback.Pool, playback.Prefab);
            }

            var instance = playback.Pool.Rent(playback.Prefab);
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
                var pool = playback.Pool;
                pool.Return(playback.Prefab, playback.Instance);
                playback.Instance = null;
                if (pool.IsRetired && pool.ActiveCount == 0) {
                    _retiredPools.Remove(pool);
                    pool.Dispose();
                }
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
