using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GameFramework.UISystem {
    /// <summary>
    /// 同じ EventSystem を使う画面の選択先を保存し、入力先の切り替え時に復元する
    /// </summary>
    public sealed class UIScreenFocus {
        private readonly List<UIScreen> _screens = new();
        private readonly Dictionary<UIScreen, GameObject> _history = new();
        private readonly List<CanvasGroup> _screenHosts = new();
        private readonly Dictionary<UIDialogEngine, UIScreen> _modalEngines = new();
        private UIScreen _current;

        /// <summary>
        /// 選択中の項目がない場合に、画面のフォーカスを復元する
        /// </summary>
        /// <returns>フォーカスを復元した場合は true</returns>
        public bool TryFocusDefault() {
            var eventSystem = EventSystem.current;
            if (eventSystem == null || eventSystem.currentSelectedGameObject != null) {
                return false;
            }

            Refresh();
            return eventSystem.currentSelectedGameObject != null || (_current != null && _current.TryFocusDefault());
        }

        /// <summary>
        /// 別の画面の表示処理を始める前に、入力を受けている画面の選択先を保存する
        /// </summary>
        internal void CaptureCurrent() {
            var eventSystem = EventSystem.current;
            if (eventSystem != null && _current != null && _current.ContainsFocus(eventSystem.currentSelectedGameObject)) {
                _history[_current] = eventSystem.currentSelectedGameObject;
            }
        }

        /// <summary>
        /// 通常画面の入力を制御するホストを登録する
        /// </summary>
        /// <param name="host">通常画面のホスト</param>
        internal void RegisterScreenHost(CanvasGroup host) {
            _screenHosts.Add(host);
            SetScreenHostInput(host, _modalEngines.Count == 0);
        }

        /// <summary>
        /// 解放する通常画面のホストを登録から外す
        /// </summary>
        /// <param name="host">解放するホスト</param>
        internal void UnregisterScreenHost(CanvasGroup host) {
            _screenHosts.Remove(host);
        }

        /// <summary>
        /// ダイアログがある間は通常画面への入力を遮断する
        /// </summary>
        /// <param name="engine">ダイアログを管理する Engine</param>
        /// <param name="active">ダイアログが表示管理下にあるか</param>
        /// <param name="front">入力を受け付けるダイアログ。表示の途中なら null</param>
        internal void SetModalActive(UIDialogEngine engine, bool active, UIScreen front = null) {
            if (active) {
                if (_modalEngines.TryGetValue(engine, out var previous) && ReferenceEquals(previous, front)) {
                    return;
                }

                _modalEngines[engine] = front;
            }
            else if (!_modalEngines.Remove(engine)) {
                return;
            }

            foreach (var host in _screenHosts) {
                SetScreenHostInput(host, _modalEngines.Count == 0);
            }

            Refresh();
        }

        /// <summary>
        /// 表示を完了した画面を登録する
        /// </summary>
        /// <param name="screen">表示された画面</param>
        internal void Show(UIScreen screen) {
            if (_screens.Contains(screen)) {
                return;
            }

            _screens.Add(screen);
            Refresh();
        }

        /// <summary>
        /// 表示を終了した画面の登録と選択履歴を削除する
        /// </summary>
        /// <param name="screen">閉じた画面</param>
        internal void Hide(UIScreen screen) {
            if (ReferenceEquals(screen, null) || !_screens.Remove(screen)) {
                return;
            }

            _history.Remove(screen);
            Refresh();
        }

        /// <summary>
        /// 入力先の切り替えに合わせて各画面の選択先を保存、復元する
        /// </summary>
        private void Refresh() {
            UIScreen next = null;
            for (var i = _screens.Count - 1; i >= 0; i--) {
                var screen = _screens[i];
                if (screen != null && !IsScreenBlocked(screen) && (screen.GetDefaultFocus() != null || _history.ContainsKey(screen))) {
                    next = screen;
                    break;
                }
            }

            var previous = _current;
            if (ReferenceEquals(previous, next)) {
                return;
            }

            _current = next;
            var eventSystem = EventSystem.current;
            if (eventSystem == null) {
                return;
            }

            var selected = eventSystem.currentSelectedGameObject;
            if (previous != null && _screens.Contains(previous) && previous.ContainsFocus(selected)) {
                _history[previous] = selected;
            }

            if (next != null) {
                if (_history.TryGetValue(next, out var target) && next.TryFocus(eventSystem, target)) {
                    return;
                }

                if (next.TryFocus(eventSystem, next.GetDefaultFocus())) {
                    return;
                }
            }

            if (previous != null && previous.ContainsFocus(selected)) {
                eventSystem.SetSelectedGameObject(null);
            }
        }

        /// <summary>
        /// ダイアログによって画面への入力が遮断されているかを判定する
        /// </summary>
        /// <param name="screen">判定する画面</param>
        /// <returns>画面への入力が遮断されている場合は true</returns>
        private bool IsScreenBlocked(UIScreen screen) {
            if (_modalEngines.Count == 0) {
                return false;
            }

            foreach (var host in _screenHosts) {
                if (host != null && screen.transform.IsChildOf(host.transform)) {
                    return true;
                }
            }

            foreach (var modal in _modalEngines) {
                if (modal.Key.OwnsScreen(screen)) {
                    return screen != modal.Value;
                }
            }

            return false;
        }

        /// <summary>
        /// ホスト配下のポインター入力の受付を切り替える
        /// </summary>
        /// <param name="host">入力を制御するホスト</param>
        /// <param name="enabled">入力を受け付けるか</param>
        private void SetScreenHostInput(CanvasGroup host, bool enabled) {
            if (host != null) {
                host.blocksRaycasts = enabled;
            }
        }
    }
}
