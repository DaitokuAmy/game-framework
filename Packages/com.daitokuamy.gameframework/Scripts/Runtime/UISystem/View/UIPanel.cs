using System;
using System.Collections;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace GameFramework.UISystem {
    /// <summary>
    /// Screen に所有される独立した部分表示
    /// </summary>
    public class UIPanel : UIScreen {
        [SerializeField, Tooltip("Screen の初回表示時に表示する")]
        private bool _initiallyVisible;

        private UIEngineOperations _operations;
        private UIScreenEntry _owner;
        private bool _selected;
        private bool _containerManaged;
        private UIPanel[] _children = Array.Empty<UIPanel>();

        /// <summary>Panel が表示されているか</summary>
        public bool IsVisible => CurrentOpenStatus == OpenStatus.Opened;

        internal UIPanel ParentPanel { get; private set; }

        /// <summary>
        /// Panel を表示する
        /// </summary>
        public UniTask ShowAsync(CancellationToken cancellationToken = default) {
            return SetVisibleAsync(true, cancellationToken);
        }

        /// <summary>
        /// Panel を非表示にする
        /// </summary>
        public UniTask HideAsync(CancellationToken cancellationToken = default) {
            return SetVisibleAsync(false, cancellationToken);
        }

        /// <summary>
        /// Panel Presenter をこの Panel に登録する
        /// </summary>
        public UniTask RegisterPresenterAsync<TPanel>(UIPanelPresenter<TPanel> presenter, CancellationToken cancellationToken = default)
            where TPanel : UIPanel {
            if (_operations == null || _owner.IsDisposed || this is not TPanel panel) {
                return UniTask.FromException(new InvalidOperationException("The panel is not bound or has an incompatible type."));
            }

            return _operations.Enqueue(() => presenter.Initialize(panel), cancellationToken, lane: _owner.OperationLane);
        }

        /// <summary>
        /// 所有する Screen と操作キューを設定する
        /// </summary>
        internal void Bind(UIScreenEntry owner, UIEngineOperations operations) {
            _owner = owner;
            _operations = operations;
            _selected = _initiallyVisible;
            ParentPanel = transform.parent == owner.Screen.transform ? null : transform.parent.GetComponentInParent<UIPanel>(true);
            if (ParentPanel != null && !ParentPanel.transform.IsChildOf(owner.Screen.transform)) {
                ParentPanel = null;
            }

            _children = GetComponentsInChildren<UIPanel>(true).Where(panel => panel != this &&
                panel.transform.parent.GetComponentInParent<UIPanel>(true) == this).ToArray();
            SuppressAutoOpen();
        }

        /// <summary>
        /// 表示選択を更新する
        /// </summary>
        internal void Select(bool selected) => _selected = selected;

        /// <summary>
        /// 個別表示からコンテナによる排他的な管理へ切り替える
        /// </summary>
        internal bool TryAssignContainer() {
            if (_containerManaged) {
                return false;
            }

            _containerManaged = true;
            Select(false);
            return true;
        }

        /// <summary>
        /// 親 Screen の表示状態と Panel の選択を反映する
        /// </summary>
        internal IEnumerator ApplySelection(bool ownerShown, bool immediate = true) {
            var visible = ownerShown && _selected && (ParentPanel == null || ParentPanel.IsVisible);
            if (!visible) {
                foreach (var child in _children.Reverse()) {
                    yield return child.ApplySelection(false, immediate);
                }
            }

            var animation = visible ? OpenAsync(immediate: immediate) : CloseAsync(immediate: immediate);
            yield return animation;
            if (animation.Exception != null) {
                throw animation.Exception;
            }

            if (visible) {
                foreach (var child in _children) {
                    yield return child.ApplySelection(true, immediate);
                }
            }
        }

        /// <summary>
        /// 失敗した切り替えから表示状態を即時に復元する
        /// </summary>
        internal void RestoreVisibility(bool ownerShown) {
            var routine = new Coroutine(ApplySelection(ownerShown));
            routine.MoveNext();
        }

        /// <summary>
        /// 選択変更を Engine の Tick へ登録する
        /// </summary>
        private UniTask SetVisibleAsync(bool visible, CancellationToken cancellationToken) {
            if (_operations == null || _owner.IsDisposed) {
                return UniTask.FromException(new InvalidOperationException("The panel is not bound to a UI engine."));
            }

            if (_containerManaged) {
                return UniTask.FromException(new InvalidOperationException("Use the panel container to change this panel."));
            }

            var previous = false;
            var started = false;
            return _operations.Enqueue(Change, cancellationToken, _ => {
                if (started) {
                    Select(previous);
                    RestoreVisibility(_owner.IsShown);
                }
            }, _owner.OperationLane);

            IEnumerator Change() {
                if (_owner.IsDisposed) {
                    throw new ObjectDisposedException(nameof(UIPanel));
                }

                previous = _selected;
                started = true;
                Select(visible);
                yield return ApplySelection(_owner.IsShown, immediate: false);
                cancellationToken.ThrowIfCancellationRequested();
            }
        }
    }
}
