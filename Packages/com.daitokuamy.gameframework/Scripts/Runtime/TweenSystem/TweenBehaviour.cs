using System;
using UnityEngine;

namespace GameFramework.TweenSystem {
    /// <summary>
    /// Tweenをループ再生するMonoBehaviourの基底クラス
    /// </summary>
    public abstract class TweenBehaviour : MonoBehaviour {
        [SerializeField, Tooltip("1サイクルの片道再生時間（秒）")]
        private float _duration = 1.0f;
        [SerializeField, Tooltip("補間方法")]
        private TweenCurve _ease = new(EaseType.Linear);
        [SerializeField, Tooltip("ループ方式")]
        private LoopType _loopType = LoopType.Restart;
        [SerializeField, Min(0.0f), Tooltip("サイクル完了後から次のサイクル開始までの待機時間（秒）")]
        private float _loopInterval;
        [SerializeField, Tooltip("サイクル時間を進める方式")]
        private TweenCycleTimeMode _timeMode = TweenCycleTimeMode.Independent;
        [SerializeField, Tooltip("共有サイクルに対する位相オフセット（秒）")]
        private float _cycleOffset;
        [SerializeField, Tooltip("有効化時に自動再生するか")]
        private bool _playOnEnable = true;
        [SerializeField, Tooltip("無効化時に開始状態へ戻すか")]
        private bool _restoreOnDisable = true;

        private TweenPlayer _tweenPlayer;
        private TweenHandle _tweenHandle;
        private double _lastClockTime;
        private bool _hasCapturedInitialState;
        private bool _isPlaying;
        private bool _isPaused;

#if UNITY_EDITOR
        private TweenPlayer _editorPreviewTweenPlayer;
        private double _editorPreviewTime;
#endif

        /// <summary>再生中かどうか</summary>
        public bool IsPlaying => _isPlaying;

        /// <summary>一時停止中かどうか</summary>
        public bool IsPaused => _isPaused;

#if UNITY_EDITOR
        /// <summary>Editor Previewに対応しているかどうか</summary>
        public bool SupportsEditorPreview => CanPreviewInEditor;

        /// <summary>Editor Previewの周期内再生位置</summary>
        public float EditorPreviewProgress => (float)((_editorPreviewTime % GetPeriod()) / GetPeriod());
#endif

        /// <summary>
        /// Tweenを先頭から再生する
        /// </summary>
        public void Play() {
            _tweenPlayer ??= new TweenPlayer();
            _tweenPlayer.CancelAll();
            _isPlaying = false;
            _isPaused = false;

            if (!_hasCapturedInitialState) {
                CaptureInitialState();
                _hasCapturedInitialState = true;
            }

            RestoreInitialState();

            var tweener = CreateTweener(_tweenPlayer, Mathf.Max(0.0001f, _duration));
            if (tweener == null) {
                throw new InvalidOperationException($"{GetType().Name}.{nameof(CreateTweener)} must return a tweener.");
            }

            tweener.SetTweenCurve(_ease);
            tweener.SetLoops(_loopType);
            tweener.SetLoopInterval(_loopInterval);
            _tweenHandle = _tweenPlayer.Play(tweener);
            _isPlaying = true;
            _isPaused = false;

            if (_timeMode != TweenCycleTimeMode.Independent) {
                SynchronizeCycle();
            }
        }

        /// <summary>
        /// Tweenを停止する
        /// </summary>
        /// <param name="restore">開始状態へ戻すか</param>
        public void Stop(bool restore = false) {
            _tweenPlayer?.CancelAll();
            _isPlaying = false;
            _isPaused = false;

            if (restore && _hasCapturedInitialState) {
                RestoreInitialState();
            }
        }

        /// <summary>
        /// Tweenを一時停止する
        /// </summary>
        public void Pause() {
            if (!_isPlaying || _isPaused) {
                return;
            }

            _tweenHandle.Pause();
            _isPaused = true;
        }

        /// <summary>
        /// Tweenを再開する
        /// </summary>
        public void Resume() {
            if (!_isPlaying || !_isPaused) {
                return;
            }

            _tweenHandle.Resume();
            _isPaused = false;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Editor Previewで変更するプロパティを登録する
        /// </summary>
        /// <param name="registry">プレビュー対象プロパティの登録先</param>
        public void RegisterEditorPreviewProperties(ITweenPreviewPropertyRegistry registry) {
            if (registry == null) {
                throw new ArgumentNullException(nameof(registry));
            }

            RegisterPreviewProperties(registry);
        }

        /// <summary>
        /// Editor Previewを開始する
        /// </summary>
        /// <param name="clockTime">Editor Previewの共有時刻</param>
        public void BeginEditorPreview(double clockTime) {
            EndEditorPreview();

            CaptureInitialState();
            _editorPreviewTweenPlayer = new TweenPlayer();

            var tweener = CreateTweener(_editorPreviewTweenPlayer, Mathf.Max(0.0001f, _duration));
            if (tweener == null) {
                throw new InvalidOperationException($"{GetType().Name}.{nameof(CreateTweener)} must return a tweener.");
            }

            tweener.SetTweenCurve(_ease);
            tweener.SetLoops(_loopType);
            tweener.SetLoopInterval(_loopInterval);
            _editorPreviewTweenPlayer.Play(tweener);

            _editorPreviewTime = _timeMode == TweenCycleTimeMode.Independent ? 0.0 : GetCyclePhase(clockTime);
            if (_editorPreviewTime > 0.0) {
                _editorPreviewTweenPlayer.Tick((float)_editorPreviewTime);
            }
        }

        /// <summary>
        /// Editor Previewを更新する
        /// </summary>
        /// <param name="deltaTime">今回進める時間（秒）</param>
        public void TickEditorPreview(float deltaTime) {
            var elapsedTime = Mathf.Max(0.0f, deltaTime);
            _editorPreviewTweenPlayer?.Tick(elapsedTime);
            _editorPreviewTime += elapsedTime;
        }

        /// <summary>
        /// Editor Previewを終了する
        /// </summary>
        public void EndEditorPreview() {
            _editorPreviewTweenPlayer?.Dispose();
            _editorPreviewTweenPlayer = null;
            _editorPreviewTime = 0.0;
        }
#endif

        /// <summary>
        /// 派生クラス固有のTweenerを生成する
        /// </summary>
        /// <param name="tweenPlayer">Tweenerを生成するPlayer</param>
        /// <param name="duration">片道再生時間</param>
        protected abstract Tweener CreateTweener(TweenPlayer tweenPlayer, float duration);

        /// <summary>
        /// Tween開始前の状態を保存する
        /// </summary>
        protected abstract void CaptureInitialState();

        /// <summary>
        /// Tween開始前の状態を復元する
        /// </summary>
        protected abstract void RestoreInitialState();

#if UNITY_EDITOR
        /// <summary>Editor Previewに対応しているかどうか</summary>
        protected virtual bool CanPreviewInEditor => false;

        /// <summary>
        /// Editor Previewで変更するプロパティを登録する
        /// </summary>
        /// <param name="registry">プレビュー対象プロパティの登録先</param>
        protected virtual void RegisterPreviewProperties(ITweenPreviewPropertyRegistry registry) {
        }
#endif

        /// <summary>
        /// 有効化時処理
        /// </summary>
        private void OnEnable() {
            CaptureInitialState();
            _hasCapturedInitialState = true;

            if (_playOnEnable) {
                Play();
            }
        }

        /// <summary>
        /// 無効化時処理
        /// </summary>
        private void OnDisable() {
            Stop(_restoreOnDisable);
            _hasCapturedInitialState = false;
        }

        /// <summary>
        /// 破棄時処理
        /// </summary>
        private void OnDestroy() {
            _tweenPlayer?.Dispose();
        }

        /// <summary>
        /// 後更新
        /// </summary>
        private void LateUpdate() {
            if (!_isPlaying || _isPaused) {
                return;
            }

            if (_timeMode == TweenCycleTimeMode.Independent) {
                _tweenPlayer.Tick(UnityEngine.Time.deltaTime);
                return;
            }

            var clockTime = GetClockTime();
            var deltaTime = clockTime - _lastClockTime;
            _lastClockTime = clockTime;

            if (deltaTime > 0.0) {
                _tweenPlayer.Tick((float)(deltaTime % GetPeriod()));
            }
        }

        /// <summary>
        /// 共有クロック上のサイクル位置へ同期する
        /// </summary>
        private void SynchronizeCycle() {
            var clockTime = GetClockTime();
            _tweenPlayer.Tick((float)GetCyclePhase(clockTime));
            _lastClockTime = clockTime;
        }

        /// <summary>
        /// 共有クロック上のサイクル位置を取得する
        /// </summary>
        /// <param name="clockTime">同期に使用する共有時刻（秒）</param>
        private double GetCyclePhase(double clockTime) {
            var period = GetPeriod();
            var phase = (clockTime + _cycleOffset) % period;
            return phase < 0.0 ? phase + period : phase;
        }

        /// <summary>
        /// 同じ状態へ戻るまでの周期を取得する
        /// </summary>
        private double GetPeriod() {
            var duration = Math.Max(0.0001, _duration);
            var cycleDuration = duration + Math.Max(0.0, _loopInterval);
            return _loopType == LoopType.Yoyo ? cycleDuration * 2.0 : cycleDuration;
        }

        /// <summary>
        /// 同期に使用する共有時刻を取得する
        /// </summary>
        private double GetClockTime() {
            return _timeMode == TweenCycleTimeMode.UnscaledTime
                ? UnityEngine.Time.unscaledTimeAsDouble
                : UnityEngine.Time.timeAsDouble;
        }
    }
}
