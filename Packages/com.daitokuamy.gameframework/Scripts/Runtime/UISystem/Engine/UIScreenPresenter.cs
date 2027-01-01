using System;
using System.Collections;

namespace GameFramework.UISystem {
    /// <summary>
    /// UIScreen の表示と View 更新に連動する Presenter
    /// </summary>
    public abstract class UIScreenPresenter : IUIScreenHandler {
        private DisposableScope _lifetime;
        private DisposableScope _showScope;
        private DisposableScope _visible;

        /// <summary>
        /// Presenter が使用する Prefab の ID
        /// </summary>
        public abstract string ScreenAssetId { get; }

        /// <summary>表示中か</summary>
        public bool IsActive => _visible != null;

        /// <summary>関連付けられた Screen</summary>
        protected UIScreen Screen { get; private set; }

        /// <summary>
        /// Screen の生成後に必要な処理を行う
        /// </summary>
        protected virtual IEnumerator InitializeRoutine(IScope scope) {
            yield break;
        }

        /// <summary>
        /// 初期化ルーチンから所有 Screen 内の Panel Presenter を登録する
        /// </summary>
        protected IEnumerator AddPanelPresenter<TPanel>(TPanel panel, UIPanelPresenter<TPanel> presenter) where TPanel : UIPanel {
            if (!panel.transform.IsChildOf(Screen.transform)) {
                throw new ArgumentException("The panel must belong to the presenter screen.", nameof(panel));
            }

            yield return presenter.Initialize(panel);
        }

        /// <summary>
        /// Screen の表示を開始する前に呼ばれる
        /// </summary>
        /// <param name="scope">表示開始から非表示完了まで有効なスコープ</param>
        protected virtual void PreShow(IScope scope) { }

        /// <summary>
        /// Screen の表示が完了した後に呼ばれる
        /// </summary>
        protected virtual void PostShow() { }

        /// <summary>
        /// 表示中に使用する購読や状態を登録する
        /// </summary>
        protected virtual void Activate(IScope scope) { }

        /// <summary>
        /// 表示中の Presenter を更新する
        /// </summary>
        protected virtual void Tick(float deltaTime) { }

        /// <summary>
        /// 表示中の Presenter を後更新する
        /// </summary>
        protected virtual void LateTick(float deltaTime) { }

        /// <summary>
        /// 表示中の処理を終了する
        /// </summary>
        protected virtual void Deactivate() { }

        /// <summary>
        /// Screen の非表示を開始する前に呼ばれる
        /// </summary>
        protected virtual void PreHide() { }

        /// <summary>
        /// Screen の非表示が完了した後に呼ばれる
        /// </summary>
        protected virtual void PostHide() { }

        /// <summary>
        /// Presenter の保持を終了する
        /// </summary>
        protected virtual void Terminate() { }

        /// <summary>
        /// Engine が Presenter を View に関連付けて初期化する
        /// </summary>
        internal IEnumerator Initialize(UIScreen screen) {
            if (_lifetime != null) {
                throw new InvalidOperationException("The presenter is already attached to a screen.");
            }

            Screen = screen;
            _lifetime = new DisposableScope();
            yield return InitializeRoutine(_lifetime);
            screen.RegisterHandler(this);
        }

        /// <summary>
        /// View と Presenter の関連付けを解除する
        /// </summary>
        internal void Release(UIScreen screen) {
            if (Screen != screen || _lifetime == null) {
                return;
            }

            try {
                screen.UnregisterHandler(this);
            }
            finally {
                Release();
            }
        }

        /// <inheritdoc/>
        void IUIScreenHandler.OnRegistered(UIScreen screen) { }

        /// <inheritdoc/>
        void IUIScreenHandler.OnUnregistered() => Release();

        /// <inheritdoc/>
        void IUIScreenHandler.PreOpen() {
            _showScope?.Dispose();
            _showScope = new DisposableScope();
            PreShow(_showScope);
        }

        /// <inheritdoc/>
        void IUIScreenHandler.PostOpen() => PostShow();

        /// <inheritdoc/>
        void IUIScreenHandler.Activate() {
            _visible = new DisposableScope();
            Activate(_visible);
        }

        /// <inheritdoc/>
        void IUIScreenHandler.Update(float deltaTime) {
            if (IsActive) {
                Tick(deltaTime);
            }
        }

        /// <inheritdoc/>
        void IUIScreenHandler.LateUpdate(float deltaTime) {
            if (IsActive) {
                LateTick(deltaTime);
            }
        }

        /// <inheritdoc/>
        void IUIScreenHandler.Deactivate() {
            var scope = _visible;
            _visible = null;
            using (scope) {
                Deactivate();
            }
        }

        /// <inheritdoc/>
        void IUIScreenHandler.PreClose() => PreHide();

        /// <inheritdoc/>
        void IUIScreenHandler.PostClose() {
            using var scope = TakeShowScope();
            PostHide();
        }

        /// <summary>
        /// Presenter のスコープを破棄する
        /// </summary>
        private void Release() {
            var lifetime = _lifetime;
            if (lifetime == null) {
                return;
            }

            _lifetime = null;
            var cleanup = new UIEngineCleanup();
            if (IsActive) {
                cleanup.Run(((IUIScreenHandler)this).Deactivate);
            }

            cleanup.Run(Terminate);
            var showScope = TakeShowScope();
            if (showScope != null) {
                cleanup.Run(showScope.Dispose);
            }

            Screen = null;
            cleanup.Run(lifetime.Dispose);
            cleanup.ThrowIfFailed();
        }

        /// <summary>
        /// 表示スコープの所有権を返し、Presenter から切り離す
        /// </summary>
        private DisposableScope TakeShowScope() {
            var scope = _showScope;
            _showScope = null;
            return scope;
        }
    }

    /// <summary>
    /// 対応する Screen 型を指定する Presenter
    /// </summary>
    public abstract class UIScreenPresenter<TScreen> : UIScreenPresenter where TScreen : UIScreen {
        /// <summary>関連付けられた Screen</summary>
        protected TScreen View => (TScreen)Screen;
    }
}
