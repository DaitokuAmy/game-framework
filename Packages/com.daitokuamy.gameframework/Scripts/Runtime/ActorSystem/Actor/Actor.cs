using System;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// アクター本体
    /// </summary>
    public sealed class Actor<TKey> : IActorRuntime<TKey> {
        private ActorViewModel _viewModel;
        private IActorPresenter _presenter;
        private IActorView _view;
        private bool _initialized;
        private bool _disposed;
        private bool _active;

        /// <summary>Viewに関連付けるActorBody</summary>
        public ActorBody Body { get; private set; }
        /// <summary>識別ID</summary>
        public TKey Id { get; private set; }
        /// <summary>アクティブ状態</summary>
        public bool IsActive => _initialized && !_disposed && _active;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public Actor() {
        }

        /// <summary>
        /// Presenterの取得
        /// </summary>
        public T GetPresenter<T>()
            where T : class {
            return _presenter as T;
        }

        /// <summary>
        /// ViewModelの取得
        /// </summary>
        public T GetViewModel<T>()
            where T : class {
            return _viewModel as T;
        }

        /// <summary>
        /// Viewの取得
        /// </summary>
        public T GetView<T>()
            where T : class {
            return _view as T;
        }

        /// <summary>
        /// アクティブ状態の設定
        /// </summary>
        /// <param name="active">有効にする場合はtrue</param>
        public void SetActive(bool active) {
            if (_active == active || !_initialized || _disposed) {
                return;
            }

            _active = active;
            if (_active) {
                _view?.Activate();
                _presenter?.Activate();
            }
            else {
                _presenter?.Deactivate();
                _view?.Deactivate();
            }
        }

        /// <summary>
        /// Actorが所有するViewModelの設定
        /// </summary>
        /// <param name="viewModel">表示状態を保持するViewModel。取り外す場合はnull</param>
        public void SetViewModel(ActorViewModel viewModel) {
            if (!_initialized || _disposed || ReferenceEquals(_viewModel, viewModel)) {
                return;
            }

            ResetViewModel();
            _viewModel = viewModel;
        }

        /// <summary>
        /// Presenterの設定
        /// </summary>
        /// <param name="presenter">設定するPresenter。取り外す場合はnull</param>
        /// <param name="prevDispose">取り外すPresenterを廃棄する場合はtrue</param>
        public void SetPresenter(IActorPresenter presenter, bool prevDispose = true) {
            ResetActorLifecycle(ref _presenter, prevDispose);
            SetActorLifecycle(presenter, ref _presenter);
        }

        /// <summary>
        /// Viewを設定する前にActorBodyを関連付ける
        /// </summary>
        /// <param name="body">所有元から借りるActorBody。取り外す場合はnull</param>
        public void SetBody(ActorBody body) {
            if (!_initialized || _disposed || ReferenceEquals(Body, body)) {
                return;
            }

            if (_view != null) {
                throw new InvalidOperationException("Detach the view before changing the actor body.");
            }

            body?.AttachToActor();
            ResetBody();
            Body = body;
        }

        /// <summary>
        /// ActorBodyにViewを関連付ける
        /// </summary>
        /// <param name="view">設定するView。取り外す場合はnull</param>
        /// <param name="prevDispose">取り外すViewを廃棄する場合はtrue</param>
        public void SetView(IActorView view, bool prevDispose = true) {
            if (!_initialized || _disposed || ReferenceEquals(_view, view)) {
                return;
            }

            if (view != null && Body == null) {
                throw new InvalidOperationException("Set the actor body before attaching a view.");
            }

            ResetView(prevDispose);
            if (view != null) {
                view.Attach(Body);
                _view = view;
                if (_active) {
                    view.Activate();
                }
            }
        }

        /// <inheritdoc/>
        void IDisposable.Dispose() {
            if (_disposed) {
                return;
            }

            _disposed = true;

            ResetActorLifecycle(ref _presenter);
            ResetView();
            ResetBody();
            ResetViewModel();

            _active = false;
        }

        /// <inheritdoc/>
        void IActorRuntime<TKey>.Initialize(TKey id) {
            if (_initialized) {
                throw new InvalidOperationException("Already initialized.");
            }

            _initialized = true;

            Id = id;
        }

        /// <inheritdoc/>
        void IActorRuntime<TKey>.Terminate() {
            if (!_initialized) {
                throw new InvalidOperationException("Not initialized.");
            }

            _initialized = false;

            Id = default;

            ResetActorLifecycle(ref _presenter);
            ResetView();
            ResetBody();
            ResetViewModel();

            _active = false;
        }

        /// <inheritdoc/>
        void IActorRuntime<TKey>.TickPresenter(float deltaTime) {
            if (IsActive) {
                _presenter?.Tick(deltaTime);
            }
        }

        /// <inheritdoc/>
        void IActorRuntime<TKey>.TickView() {
            if (IsActive) {
                _view?.Tick();
            }
        }

        /// <inheritdoc/>
        void IActorRuntime<TKey>.TickBody() {
            if (IsActive) {
                Body?.Tick();
            }
        }

        /// <inheritdoc/>
        void IActorRuntime<TKey>.LateTickPresenter(float deltaTime) {
            if (IsActive) {
                _presenter?.LateTick(deltaTime);
            }
        }

        /// <inheritdoc/>
        void IActorRuntime<TKey>.LateTickView() {
            if (IsActive) {
                _view?.LateTick();
            }
        }

        /// <inheritdoc/>
        void IActorRuntime<TKey>.LateTickBody() {
            if (IsActive) {
                Body?.LateTick();
            }
        }

        /// <summary>
        /// Viewを無効化し、ActorBodyから取り外す
        /// </summary>
        /// <param name="dispose">取り外したViewを廃棄する場合はtrue</param>
        private void ResetView(bool dispose = true) {
            var view = _view;
            if (view == null) {
                return;
            }

            _view = null;
            if (_active) {
                view.Deactivate();
            }

            view.Detach();
            if (dispose) {
                view.Dispose();
            }
        }

        /// <summary>
        /// ActorBodyとの関連付けを解除する
        /// </summary>
        private void ResetBody() {
            Body?.DetachFromActor();
            Body = null;
        }

        /// <summary>
        /// ViewModelの解放
        /// </summary>
        private void ResetViewModel() {
            var viewModel = _viewModel;
            _viewModel = null;
            viewModel?.Dispose();
        }

        /// <summary>
        /// IActorLifecycleの設定
        /// </summary>
        /// <param name="target">設定対象</param>
        /// <param name="field">設定先のフィールド</param>
        private void SetActorLifecycle<T>(T target, ref T field)
            where T : class, IActorLifecycle {
            if (!_initialized || _disposed) {
                return;
            }

            field = target;
            if (_active) {
                field?.Activate();
            }
        }

        /// <summary>
        /// IActorLifecycleの除外処理
        /// </summary>
        /// <param name="field">取り外し対象のフィールド</param>
        /// <param name="dispose">取り外した対象を廃棄する場合はtrue</param>
        private void ResetActorLifecycle<T>(ref T field, bool dispose = true)
            where T : class, IActorLifecycle {
            if (field == null) {
                return;
            }

            if (_active) {
                field.Deactivate();
            }

            if (dispose) {
                field.Dispose();
            }

            field = null;
        }
    }
}
