using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace GameFramework.UISystem {
    /// <summary>
    /// Screen のロード、表示および View と Presenter の更新を管理する
    /// </summary>
    public sealed class UIScreenEngine : IDisposable {
        private readonly IUIScreenPrefabLoader _loader;
        private readonly UIEngineViewHost _host;
        private readonly UIEngineOperations _operations = new();
        private readonly Dictionary<Type, UIScreenEntry> _entries = new();
        private bool _disposed;

        /// <summary>
        /// Prefab ローダーと生成先を指定して Engine を生成する
        /// </summary>
        public UIScreenEngine(IUIScreenPrefabLoader loader, Transform parent) {
            _loader = loader ?? throw new ArgumentNullException(nameof(loader));
            _host = CreateHost(parent, nameof(UIScreenEngine));
        }

        /// <summary>
        /// Presenter の型をキーに Screen をロードする
        /// </summary>
        public UniTask LoadAsync<TScreen, TPresenter>(Func<TPresenter> createPresenter, CancellationToken cancellationToken = default)
            where TScreen : UIScreen
            where TPresenter : UIScreenPresenter<TScreen> {
            UIScreenEntry entry = null;
            return _operations.Enqueue(Load, cancellationToken, _ => {
                if (entry != null) {
                    _entries.Remove(typeof(TPresenter));
                    entry.Dispose();
                }
            }, typeof(TPresenter));

            IEnumerator Load() {
                if (_entries.ContainsKey(typeof(TPresenter))) {
                    throw new InvalidOperationException($"Presenter '{typeof(TPresenter).Name}' is already loaded.");
                }

                entry = new UIScreenEntry(_loader, _host, _operations, createPresenter(), typeof(TPresenter));
                _entries.Add(typeof(TPresenter), entry);
                yield return entry.Load<TScreen>(cancellationToken);
            }
        }

        /// <summary>
        /// ロード済みの Screen を表示する
        /// </summary>
        public UniTask ShowAsync<TPresenter>(bool immediate = false, CancellationToken cancellationToken = default,
            TransitionDirection direction = TransitionDirection.Forward)
            where TPresenter : UIScreenPresenter {
            return Show<TPresenter>(null, immediate, cancellationToken, direction);
        }

        /// <summary>
        /// 表示パラメーターを設定して Screen を表示する
        /// </summary>
        public UniTask ShowAsync<TScreen, TPresenter, TParameter>(TParameter parameter, bool immediate = false,
            CancellationToken cancellationToken = default)
            where TScreen : UIScreen
            where TPresenter : UIScreenPresenter<TScreen, TParameter> {
            return Show<TPresenter>(presenter => presenter.Configure(parameter), immediate, cancellationToken);
        }

        /// <summary>
        /// Screen を保持したまま非表示にする
        /// </summary>
        public UniTask HideAsync<TPresenter>(bool immediate = false, CancellationToken cancellationToken = default,
            TransitionDirection direction = TransitionDirection.Forward)
            where TPresenter : UIScreenPresenter {
            UIScreenEntry entry = null;
            return _operations.Enqueue(Hide, cancellationToken, _ => entry?.CloseImmediately(), typeof(TPresenter));

            IEnumerator Hide() {
                entry = Find<TPresenter>();
                yield return entry.Hide(immediate, cancellationToken, direction);
            }
        }

        /// <summary>
        /// Screen を非表示にして Prefab と Presenter を解放する
        /// </summary>
        public UniTask UnloadAsync<TPresenter>(CancellationToken cancellationToken = default) where TPresenter : UIScreenPresenter {
            UIScreenEntry entry = null;
            return _operations.Enqueue(Unload, cancellationToken, _ => entry?.Dispose(), typeof(TPresenter));

            IEnumerator Unload() {
                if (_entries.Remove(typeof(TPresenter), out entry)) {
                    yield return entry.Hide(true, default);
                    entry.Dispose();
                    entry = null;
                }
            }
        }

        /// <summary>
        /// ロード済み Presenter を取得する
        /// </summary>
        public bool TryGetPresenter<TPresenter>(out TPresenter presenter) where TPresenter : UIScreenPresenter {
            presenter = _entries.TryGetValue(typeof(TPresenter), out var entry) && entry.IsLoaded
                ? (TPresenter)entry.Presenter
                : null;
            return presenter != null;
        }

        /// <summary>
        /// 指定された Presenter の Screen が表示中かを取得する
        /// </summary>
        public bool IsVisible<TPresenter>() where TPresenter : UIScreenPresenter {
            return _entries.TryGetValue(typeof(TPresenter), out var entry) && entry.IsShown;
        }

        /// <summary>
        /// View と Presenter を更新し、保留中の UI 操作を一フレーム進める
        /// </summary>
        public void Tick(float deltaTime) {
            if (!_disposed) {
                ((IUIService)_host).Update(deltaTime);
                _operations.Tick();
            }
        }

        /// <summary>
        /// View と Presenter の後更新を行う
        /// </summary>
        public void LateTick(float deltaTime) {
            if (!_disposed) {
                ((IUIService)_host).LateUpdate(deltaTime);
            }
        }

        /// <inheritdoc/>
        public void Dispose() {
            if (_disposed) {
                return;
            }

            _disposed = true;
            var cleanup = new UIEngineCleanup();
            foreach (var entry in _entries.Values) {
                cleanup.Run(entry.Dispose);
            }

            _entries.Clear();
            cleanup.Run(_operations.Dispose);
            cleanup.Run(((IDisposable)_host).Dispose);
            cleanup.Run(() => UnityEngine.Object.Destroy(_host.gameObject));
            cleanup.ThrowIfFailed();
        }

        /// <summary>
        /// Engine の管理対象をまとめる View ホストを生成する
        /// </summary>
        internal static UIEngineViewHost CreateHost(Transform parent, string name) {
            var root = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            var rect = (RectTransform)root.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var host = root.AddComponent<UIEngineViewHost>();
            ((IUIService)host).Initialize();
            return host;
        }

        /// <summary>
        /// 表示パラメーターの設定を含めて表示処理を予約する
        /// </summary>
        private UniTask Show<TPresenter>(Action<TPresenter> configure, bool immediate, CancellationToken cancellationToken,
            TransitionDirection direction = TransitionDirection.Forward)
            where TPresenter : UIScreenPresenter {
            UIScreenEntry entry = null;
            return _operations.Enqueue(ShowRoutine, cancellationToken, _ => entry?.CloseImmediately(), typeof(TPresenter));

            IEnumerator ShowRoutine() {
                entry = Find<TPresenter>();
                configure?.Invoke((TPresenter)entry.Presenter);
                yield return entry.Show(immediate, cancellationToken, direction);
            }
        }

        /// <summary>
        /// Presenter 型に対応するロード済み Screen を取得する
        /// </summary>
        private UIScreenEntry Find<TPresenter>() where TPresenter : UIScreenPresenter {
            if (_entries.TryGetValue(typeof(TPresenter), out var entry)) {
                return entry;
            }

            throw new InvalidOperationException($"Presenter '{typeof(TPresenter).Name}' is not loaded.");
        }
    }
}
