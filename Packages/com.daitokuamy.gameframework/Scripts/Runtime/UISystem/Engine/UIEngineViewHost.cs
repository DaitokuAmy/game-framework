using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameFramework.UISystem {
    /// <summary>
    /// Engine が所有する View の登録、開始、更新、破棄を管理する
    /// </summary>
    internal sealed class UIEngineViewHost : MonoBehaviour, IDisposable {
        private readonly List<UIView> _views = new();
        private readonly List<UIView> _pendingViews = new();
        private bool _disposed;

        /// <summary>
        /// 指定された階層の View を初期化する
        /// </summary>
        /// <param name="root">View を探索する親オブジェクト</param>
        internal void InitializeViews(GameObject root) {
            foreach (var view in root.GetComponentsInChildren<UIView>(true)) {
                view.Initialize(this);
            }
        }

        /// <summary>
        /// 次回の更新から View を管理対象に追加する
        /// </summary>
        internal void Register(UIView view) => _pendingViews.Add(view);

        /// <summary>
        /// View を管理対象から外す
        /// </summary>
        internal void Unregister(UIView view) {
            _pendingViews.Remove(view);
            var index = _views.IndexOf(view);
            if (index >= 0) {
                _views[index] = null;
            }
        }

        /// <summary>
        /// 登録済み View の通常更新を進める
        /// </summary>
        internal void Tick(float deltaTime) {
            StartPendingViews();
            for (var i = 0; i < _views.Count; i++) {
                var view = _views[i];
                if (view != null) {
                    view.Tick(deltaTime);
                }
            }
        }

        /// <summary>
        /// 登録済み View の後更新を進める
        /// </summary>
        internal void LateTick(float deltaTime) {
            StartPendingViews();
            for (var i = 0; i < _views.Count; i++) {
                var view = _views[i];
                if (view != null) {
                    view.LateTick(deltaTime);
                }
            }
        }

        /// <inheritdoc/>
        public void Dispose() {
            if (_disposed) {
                return;
            }

            _disposed = true;
            _views.AddRange(_pendingViews);
            var views = _views.ToArray();
            _views.Clear();
            _pendingViews.Clear();
            var cleanup = new UIEngineCleanup();
            for (var i = views.Length - 1; i >= 0; i--) {
                if (views[i] is { } view) {
                    cleanup.Run(((IDisposable)view).Dispose);
                }
            }

            cleanup.ThrowIfFailed();
        }

        /// <summary>
        /// 登録された View の開始処理を実行する
        /// </summary>
        private void StartPendingViews() {
            _views.RemoveAll(view => view == null);
            var startIndex = _views.Count;
            _views.AddRange(_pendingViews);
            _pendingViews.Clear();
            for (var i = startIndex; i < _views.Count; i++) {
                var view = _views[i];
                if (view != null) {
                    view.StartView();
                }
            }
        }
    }
}
