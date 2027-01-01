using System;
using System.Collections.Generic;
using GameFramework;
using GameFramework.UISystem;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// 複数の表示要求で共有する暗幕
    /// </summary>
    public sealed class BackdropUIScreen : UIScreen {
        /// <summary>
        /// 暗幕の表示要求を保持するハンドル
        /// </summary>
        private sealed class Handle : IDisposable {
            private readonly Func<int> _getSortingOrder;
            private BackdropUIScreen _owner;

            /// <summary>要求された暗幕の描画順</summary>
            public int SortingOrder => _getSortingOrder();

            /// <summary>
            /// 暗幕の描画順と管理元を設定する
            /// </summary>
            /// <param name="owner">暗幕を管理する Screen</param>
            /// <param name="getSortingOrder">暗幕の現在の描画順を取得する処理</param>
            public Handle(BackdropUIScreen owner, Func<int> getSortingOrder) {
                _owner = owner;
                _getSortingOrder = getSortingOrder;
            }

            /// <inheritdoc/>
            public void Dispose() {
                var owner = _owner;
                Invalidate();
                owner?.Release(this);
            }

            /// <summary>
            /// 管理元との接続を解除する
            /// </summary>
            public void Invalidate() => _owner = null;
        }

        [SerializeField, Tooltip("暗幕の描画順を設定する Canvas")]
        private Canvas _canvas;
        [SerializeField, Min(0), Tooltip("表示時のフェード時間")]
        private float _showDuration = 0.2f;
        [SerializeField, Min(0), Tooltip("非表示時のフェード時間")]
        private float _hideDuration = 0.2f;

        private readonly HashSet<Handle> _handles = new();

        /// <summary>
        /// 暗幕の表示を要求する
        /// </summary>
        /// <param name="sortingOrder">暗幕の描画順</param>
        /// <returns>破棄すると表示要求を解除するハンドル</returns>
        public IDisposable Show(int sortingOrder) => Show(() => sortingOrder);
        /// <summary>
        /// 描画順に追従する暗幕の表示を要求
        /// </summary>
        /// <param name="getSortingOrder">暗幕の現在の描画順を取得する処理</param>
        /// <returns>破棄すると表示要求を解除するハンドル</returns>
        public IDisposable Show(Func<int> getSortingOrder) {
            var handle = new Handle(this, getSortingOrder);
            _handles.Add(handle);
            RefreshSortingOrder();
            return handle;
        }

        /// <inheritdoc/>
        protected override void InitializeInternal(IScope scope) {
            base.InitializeInternal(scope);
            CanvasGroup.alpha = 0;
            CanvasGroup.blocksRaycasts = false;
        }

        /// <inheritdoc/>
        protected override void LateUpdateInternal(float deltaTime) {
            base.LateUpdateInternal(deltaTime);
            var showing = _handles.Count > 0;
            if (showing) {
                RefreshSortingOrder();
            }

            var target = showing ? 1.0f : 0.0f;
            var duration = showing ? _showDuration : _hideDuration;
            CanvasGroup.alpha = duration > 0
                ? Mathf.MoveTowards(CanvasGroup.alpha, target, Time.unscaledDeltaTime / duration)
                : target;
        }

        /// <inheritdoc/>
        protected override void DisposeInternal() {
            foreach (var handle in _handles) {
                handle.Invalidate();
            }

            _handles.Clear();
            base.DisposeInternal();
        }

        /// <summary>
        /// 表示要求を解除する
        /// </summary>
        private void Release(Handle handle) {
            _handles.Remove(handle);
            if (_handles.Count > 0) {
                RefreshSortingOrder();
            }
        }

        /// <summary>
        /// 有効な要求の最大描画順を反映する
        /// </summary>
        private void RefreshSortingOrder() {
            var sortingOrder = int.MinValue;
            foreach (var handle in _handles) {
                sortingOrder = Mathf.Max(sortingOrder, handle.SortingOrder);
            }

            if (_canvas.sortingOrder != sortingOrder) {
                _canvas.sortingOrder = sortingOrder;
            }
        }
    }
}
