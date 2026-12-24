using System;
using System.Collections;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameFramework.UISystem {
    /// <summary>
    /// Prefab の取得から Screen の解放までを所有する
    /// </summary>
    internal sealed class UIScreenEntry : IDisposable {
        private readonly IUIScreenPrefabLoader _loader;
        private readonly UIEngineViewHost _host;
        private readonly UIEngineOperations _operations;
        private readonly string _assetId;
        private readonly UIScreenPresenter _presenter;
        private GameObject _instance;
        private UniTask<GameObject>? _pendingLoad;
        private bool _ownsAsset;
        private UIPanel[] _panels = Array.Empty<UIPanel>();

        internal UIScreen Screen { get; private set; }
        internal UIScreenPresenter Presenter => _presenter;
        internal bool IsLoaded { get; private set; }
        internal bool IsShown { get; private set; }
        internal bool IsDisposed { get; private set; }
        internal object OperationLane { get; }

        /// <summary>
        /// Presenter とロード先を保持する
        /// </summary>
        internal UIScreenEntry(IUIScreenPrefabLoader loader, UIEngineViewHost host, UIEngineOperations operations, UIScreenPresenter presenter, object operationLane = null) {
            _loader = loader;
            _host = host;
            _operations = operations;
            _presenter = presenter;
            OperationLane = operationLane;
            _assetId = presenter.ScreenAssetId;
        }

        /// <summary>
        /// Prefab を読み込み、Engine の Tick で View と Presenter を初期化する
        /// </summary>
        internal IEnumerator Load<TScreen>(CancellationToken cancellationToken, bool initializePresenter = true) where TScreen : UIScreen {
            _pendingLoad = _loader.LoadAsync(_assetId, cancellationToken);
            var operation = _pendingLoad.Value;
            yield return UIEngineOperations.WaitForLoad(operation);
            _pendingLoad = null;
            var prefab = operation.GetAwaiter().GetResult();
            if (prefab == null) {
                throw new InvalidOperationException($"UI prefab '{_assetId}' was not found.");
            }

            _ownsAsset = true;
            cancellationToken.ThrowIfCancellationRequested();
            _instance = Object.Instantiate(prefab, _host.transform, false);
            Screen = _instance.GetComponent<TScreen>();
            if (Screen == null) {
                throw new InvalidOperationException($"UI prefab '{_assetId}' must have {typeof(TScreen).Name} on its root.");
            }

            Screen.SuppressAutoOpen();
            _panels = Screen.GetComponentsInChildren<UIPanel>(true)
                .Where(panel => panel != Screen).ToArray();
            foreach (var panel in _panels) {
                panel.Bind(this, _operations);
            }

            foreach (var container in Screen.GetComponentsInChildren<UIPanelContainer>(true)) {
                container.Bind(this, _operations);
            }

            _host.InitializeViews(_instance);

            foreach (var panel in _panels) {
                panel.StartView();
                panel.InitializeHiddenForEngine();
            }

            Screen.StartView();
            Screen.InitializeHiddenForEngine();
            if (initializePresenter) {
                yield return _presenter.Initialize(Screen);
            }

            cancellationToken.ThrowIfCancellationRequested();
            IsLoaded = true;
        }

        /// <summary>
        /// Dialog の表示要求に対応する Presenter を初期化する
        /// </summary>
        internal IEnumerator InitializePresenter() => _presenter.Initialize(Screen);

        /// <summary>
        /// Dialog の表示要求が終了した Presenter を解放する
        /// </summary>
        internal void ReleasePresenter() => _presenter.Release(Screen);

        /// <summary>
        /// Screen を開き、選択されている Panel を表示する
        /// </summary>
        internal IEnumerator Show(bool immediate, CancellationToken cancellationToken, TransitionDirection direction = TransitionDirection.Forward) {
            if (IsShown) {
                yield break;
            }

            var animation = Screen.OpenAsync(direction, immediate);
            yield return animation;
            if (animation.Exception != null) {
                throw animation.Exception;
            }

            IsShown = true;
            foreach (var panel in _panels.Where(panel => panel.ParentPanel == null)) {
                yield return panel.ApplySelection(true);
            }

            cancellationToken.ThrowIfCancellationRequested();
            foreach (var group in Screen.GetComponentsInChildren<SelectableNavigationGroup>(false)) {
                group.Refresh();
            }
        }

        /// <summary>
        /// Panel を停止してから Screen を閉じる
        /// </summary>
        internal IEnumerator Hide(bool immediate, CancellationToken cancellationToken, TransitionDirection direction = TransitionDirection.Forward) {
            if (!IsShown) {
                yield break;
            }

            foreach (var panel in _panels.Reverse().Where(panel => panel.ParentPanel == null)) {
                yield return panel.ApplySelection(false);
            }

            var animation = Screen.CloseAsync(direction, immediate);
            yield return animation;
            if (animation.Exception != null) {
                throw animation.Exception;
            }

            IsShown = false;
            cancellationToken.ThrowIfCancellationRequested();
        }

        /// <summary>
        /// 実行途中の表示を閉じて状態を揃える
        /// </summary>
        internal void CloseImmediately() {
            IsShown = false;
            foreach (var panel in _panels.Reverse()) {
                panel.CloseAsync(immediate: true, force: true);
            }

            Screen.CloseAsync(immediate: true, force: true);
        }

        /// <inheritdoc/>
        public void Dispose() {
            if (IsDisposed) {
                return;
            }

            IsDisposed = true;
            IsLoaded = false;
            IsShown = false;
            if (_pendingLoad is { } pending) {
                _pendingLoad = null;
                ReleasePendingLoad(pending).Forget();
            }

            var cleanup = new UIEngineCleanup();
            if (Screen != null) {
                cleanup.Run(() => _presenter.Release(Screen));
            }

            if (_instance != null) {
                var instance = _instance;
                _instance = null;
                cleanup.Run(() => instance.SetActive(false));
                foreach (var view in instance.GetComponentsInChildren<UIView>(true).Reverse()) {
                    cleanup.Run(((IDisposable)view).Dispose);
                }

                cleanup.Run(() => Object.Destroy(instance));
            }

            if (_ownsAsset) {
                _ownsAsset = false;
                cleanup.Run(() => _loader.Unload(_assetId));
            }

            cleanup.ThrowIfFailed();
        }

        /// <summary>
        /// Engine の破棄後に取得できた Prefab の参照を返す
        /// </summary>
        private async UniTask ReleasePendingLoad(UniTask<GameObject> load) {
            var (canceled, prefab) = await load.SuppressCancellationThrow();
            if (!canceled && prefab != null) {
                await UniTask.SwitchToMainThread();
                _loader.Unload(_assetId);
            }
        }
    }
}
