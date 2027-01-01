using UnityEngine;

namespace GameFramework.VfxSystem {
    /// <summary>
    /// 配置位置からプール管理された ParticleSystem を再生する
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AutoPooledParticleSystem : MonoBehaviour {
        /// <summary>
        /// 画面外から戻ったときの再生位置
        /// </summary>
        public enum ResumeMode {
            /// <summary>先頭から再生</summary>
            Restart,
            /// <summary>再生要求からの経過時間まで早送り</summary>
            CatchUp,
        }

        [SerializeField, Tooltip("ルートに ParticleSystem を持ち、Transform と粒子コンポーネントだけで構成する Prefab")]
        private ParticleSystem _prefab;
        [SerializeField, Tooltip("再生に使う Pool のタグ。空欄はデフォルト Pool")]
        private string _poolTag;
        [SerializeField, Tooltip("有効化と同時に再生を要求する")]
        private bool _playOnEnable = true;
        [SerializeField, Min(0.0f), Tooltip("Prefab 内の各 ParticleSystem の Simulation Speed に掛ける倍率")]
        private float _playbackSpeed = 1.0f;
        [SerializeField, Tooltip("Prefab の貸出判定範囲の中心に加える Player ローカル空間のオフセット")]
        private Vector3 _cullingCenterOffset;
        [SerializeField, Min(0.0f), Tooltip("発生源と粒子が全カメラの画面外に出てから返却するまでの秒数")]
        private float _releaseDelay = 0.25f;
        [SerializeField, Min(0.0f), Tooltip("粒子 Renderer の Bounds に加えるワールド空間での余白")]
        private float _releasePadding = 0.25f;
        [SerializeField]
        private ResumeMode _resumeMode;
        [SerializeField, Min(0.0f), Tooltip("復帰時に早送りする再生位置の上限（秒）。時間の基準はルート ParticleSystem に従う")]
        private float _maxCatchUpTime = 5.0f;

        /// <summary>再生する Prefab</summary>
        public ParticleSystem Prefab => _prefab;
        /// <summary>次回の再生から使う Pool のタグ。空文字はデフォルト Pool</summary>
        public string PoolTag {
            get => ParticleSystemPlayback.NormalizePoolTag(_poolTag);
            set => _poolTag = ParticleSystemPlayback.NormalizePoolTag(value);
        }
        /// <summary>有効化時に再生を要求するか</summary>
        public bool PlayOnEnable => _playOnEnable;
        /// <summary>Prefab に対する再生速度倍率</summary>
        public float PlaybackSpeed {
            get => Mathf.Max(0.0f, _playbackSpeed);
            set {
                _playbackSpeed = Mathf.Max(0.0f, value);
                ParticleSystemPlayback.UpdateSpeed(this);
            }
        }
        /// <summary>貸出判定範囲に加える Player ローカル空間の中心オフセット</summary>
        public Vector3 CullingCenterOffset {
            get => _cullingCenterOffset;
            set => _cullingCenterOffset = value;
        }
        /// <summary>画面外に出てから返却するまでの秒数</summary>
        internal float ReleaseDelay => _releaseDelay;
        /// <summary>粒子のワールド Bounds に加える片側の余白</summary>
        internal float ReleasePadding => _releasePadding;
        /// <summary>復帰時の再生方式</summary>
        internal ResumeMode Resume => _resumeMode;
        /// <summary>復帰時に早送りする再生位置の上限</summary>
        internal float MaxCatchUpTime => _maxCatchUpTime;

        /// <summary>
        /// 自動再生を要求する
        /// </summary>
        private void OnEnable() {
            if (_playOnEnable) {
                Play();
            }
        }

        /// <summary>
        /// 再生要求を解除する
        /// </summary>
        private void OnDisable() {
            Stop();
        }

        /// <summary>
        /// 先頭からの再生を要求する
        /// </summary>
        public void Play() {
            ParticleSystemPlayback.Play(this);
        }

        /// <summary>
        /// 再生を終了し、貸出中のインスタンスを返却する
        /// </summary>
        public void Stop() {
            ParticleSystemPlayback.Stop(this);
        }

        /// <summary>
        /// 配置の変換時に再生用 Prefab を設定する
        /// </summary>
        /// <param name="prefab">生成した ParticleSystem Prefab</param>
        internal void SetConvertedPrefab(ParticleSystem prefab) {
            _prefab = prefab;
        }
    }
}
