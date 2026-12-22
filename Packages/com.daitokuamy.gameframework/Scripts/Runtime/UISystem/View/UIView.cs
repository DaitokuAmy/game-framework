using UnityEngine;
using System;
using System.Collections;
using System.Linq;
using System.Threading;

namespace GameFramework.UISystem {
    /// <summary>
    /// UIViewクラス
    /// </summary>
    public class UIView : MonoBehaviour, IDisposable {
        private UIEngineViewHost _host;
        // 開始済みフラグ
        private bool _started = false;
        // 廃棄済みフラグ
        private bool _disposed = false;
        // コルーチン再生用
        private CoroutineRunner _coroutineRunner;
        // 初期化用スコープ
        private DisposableScope _scope;

        /// <summary>アクティブな状態か</summary>
        public virtual bool IsActive => isActiveAndEnabled;
        /// <summary>RectTransform</summary>
        public RectTransform RectTransform { get; private set; }
        /// <summary>現在更新中のDeltaTime</summary>
        protected float DeltaTime { get; private set; }

        /// <summary>
        /// Engine の Host に所属する View として初期化する
        /// </summary>
        /// <param name="host">View を管理する Host</param>
        internal void Initialize(UIEngineViewHost host) {
            if (_disposed || _host != null) {
                return;
            }

            _host = host;
            RectTransform = (RectTransform)transform;
            _scope = new DisposableScope();
            _coroutineRunner = new CoroutineRunner();

            InitializeInternal(_scope);
            host.Register(this);
        }

        /// <summary>
        /// 初期化済みの View を開始する
        /// </summary>
        internal void StartView() {
            if (_disposed || _started || _host == null) {
                return;
            }

            _started = true;

            StartInternal(_scope);
        }

        /// <inheritdoc/>
        void IDisposable.Dispose() {
            if (_host == null || _disposed) {
                return;
            }
            
            _host.Unregister(this);

            _disposed = true;

            using (_scope) {
                using (_coroutineRunner) {
                    DisposeInternal();
                }
            }
        }

        /// <summary>
        /// View の通常更新を進める
        /// </summary>
        internal void Tick(float deltaTime) {
            DeltaTime = deltaTime;
            _coroutineRunner.Update();

            if (!_disposed && IsActive) {
                UpdateInternal(deltaTime);
            }
        }

        /// <summary>
        /// View の後更新を進める
        /// </summary>
        internal void LateTick(float deltaTime) {
            if (IsActive) {
                LateUpdateInternal(deltaTime);
            }
        }

        /// <summary>
        /// 同じ Host の管理下に View を生成する
        /// </summary>
        protected T InstantiateView<T>(T origin, Transform parent, bool worldPositionSpace = false)
            where T : UIView {
            var instance = Instantiate(origin.gameObject, parent, worldPositionSpace);
            var views = instance.GetComponentsInChildren<UIView>(true);
            foreach (var view in views) {
                view.Initialize(_host);
            }

            var foundView = views.OfType<T>().FirstOrDefault();
            if (foundView == null) {
                Debug.LogError($"Not found instantiate view component. [{typeof(T).Name}]");
                return default;
            }

            return foundView;
        }

        /// <summary>
        /// マニュアル初期化（InstantiateViewを呼べない場合に使用してください）
        /// </summary>
        protected void ManualInitialize(GameObject target) {
            _host.InitializeViews(target);
        }

        /// <summary>
        /// 独自コルーチンの開始
        /// </summary>
        protected Coroutine StartCoroutine(IEnumerator enumerator, Action onCompleted = null,
            Action onCanceled = null, Action<Exception> onError = null, CancellationToken cancellationToken = default) {
            return _coroutineRunner.StartCoroutine(enumerator, onCompleted, onCanceled, onError, cancellationToken);
        }

        /// <summary>
        /// 独自コルーチンの停止
        /// </summary>
        protected void StopCoroutine(Coroutine coroutine) {
            _coroutineRunner.StopCoroutine(coroutine);
        }

        /// <summary>
        /// 初期化処理
        /// </summary>
        protected virtual void InitializeInternal(IScope scope) {
        }

        /// <summary>
        /// 開始時処理
        /// </summary>
        protected virtual void StartInternal(IScope scope) {
        }

        /// <summary>
        /// 更新処理
        /// </summary>
        /// <param name="deltaTime">変位時間</param>
        protected virtual void UpdateInternal(float deltaTime) {
        }

        /// <summary>
        /// 後更新処理
        /// </summary>
        /// <param name="deltaTime">変位時間</param>
        protected virtual void LateUpdateInternal(float deltaTime) {
        }

        /// <summary>
        /// 廃棄処理
        /// </summary>
        protected virtual void DisposeInternal() {
        }

        /// <summary>
        /// 廃棄時処理
        /// </summary>
        private void OnDestroy() {
            ((IDisposable)this).Dispose();
        }
    }
}
