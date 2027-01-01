using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace GameFramework.UISystem {
    /// <summary>
    /// 同じ Screen 内でキーに対応する Panel を一つ選択する
    /// </summary>
    public sealed class UIPanelContainer : MonoBehaviour {
        [Serializable]
        private sealed class Entry {
            [SerializeField] private string _key;
            [SerializeField] private UIPanel _panel;

            internal string Key => _key;
            internal UIPanel Panel => _panel;
        }

        [SerializeField] private Entry[] _entries = Array.Empty<Entry>();
        [SerializeField] private string _initialKey;

        private readonly Dictionary<string, UIPanel> _panels = new();
        private UIScreenEntry _owner;
        private UIEngineOperations _operations;

        /// <summary>選択されているキー</summary>
        public string CurrentKey { get; private set; }

        /// <summary>選択されている Panel</summary>
        public UIPanel CurrentPanel { get; private set; }

        /// <summary>
        /// 指定キーの Panel への切り替えを予約する
        /// </summary>
        public UniTask ChangeAsync(string key, CancellationToken cancellationToken = default) {
            return ChangeAsync(key, false, cancellationToken);
        }

        /// <summary>
        /// 指定キーの Panel への切り替えを予約し、即時表示を選べる
        /// </summary>
        public UniTask ChangeAsync(string key, bool immediate, CancellationToken cancellationToken = default) {
            if (string.IsNullOrEmpty(key) || !_panels.TryGetValue(key, out var panel)) {
                return UniTask.FromException(new ArgumentException("Unknown panel key.", nameof(key)));
            }

            return EnqueueChange(key, panel, immediate, cancellationToken);
        }

        /// <summary>
        /// 選択中の Panel の非表示を予約する
        /// </summary>
        public UniTask HideCurrentAsync(CancellationToken cancellationToken = default) {
            if (_operations == null) {
                return UniTask.FromException(new InvalidOperationException("The panel container is not bound to a UI engine."));
            }

            return EnqueueChange(null, null, false, cancellationToken);
        }

        /// <summary>
        /// Panel の所属と初期選択を検証して登録する
        /// </summary>
        internal void Bind(UIScreenEntry owner, UIEngineOperations operations) {
            _owner = owner;
            _operations = operations;
            foreach (var entry in _entries) {
                if (entry.Panel == null || !entry.Panel.transform.IsChildOf(owner.Screen.transform) ||
                    string.IsNullOrEmpty(entry.Key) || !_panels.TryAdd(entry.Key, entry.Panel) ||
                    !entry.Panel.TryAssignContainer()) {
                    throw new InvalidOperationException("Each panel entry must have a unique key and belong to the same screen.");
                }

            }

            if (!string.IsNullOrEmpty(_initialKey)) {
                if (!_panels.TryGetValue(_initialKey, out var panel)) {
                    throw new InvalidOperationException($"Unknown initial panel key '{_initialKey}'.");
                }

                CurrentKey = _initialKey;
                CurrentPanel = panel;
                panel.Select(true);
            }
        }

        /// <summary>
        /// 選択変更を予約し、失敗時には変更前の選択を復元する
        /// </summary>
        private UniTask EnqueueChange(string key, UIPanel panel, bool immediate, CancellationToken cancellationToken) {
            string previousKey = null;
            UIPanel previous = null;
            var started = false;
            return _operations.Enqueue(Run, cancellationToken, _ => {
                if (!started) {
                    return;
                }

                if (panel != null && panel != previous) {
                    panel.Select(false);
                    panel.RestoreVisibility(_owner.IsShown);
                }

                CurrentKey = previousKey;
                CurrentPanel = previous;
                if (previous != null) {
                    previous.Select(true);
                    previous.RestoreVisibility(_owner.IsShown);
                }
            }, _owner.OperationLane);

            IEnumerator Run() {
                previousKey = CurrentKey;
                previous = CurrentPanel;
                started = !_owner.IsDisposed;
                yield return Change(key, panel, immediate, cancellationToken);
            }
        }

        /// <summary>
        /// 以前の Panel を閉じてから新しい Panel を表示する
        /// </summary>
        private IEnumerator Change(string key, UIPanel panel, bool immediate, CancellationToken cancellationToken) {
            if (_owner.IsDisposed) {
                throw new ObjectDisposedException(nameof(UIPanelContainer));
            }

            if (CurrentPanel == panel) {
                yield break;
            }

            if (CurrentPanel != null) {
                CurrentPanel.Select(false);
                yield return CurrentPanel.ApplySelection(_owner.IsShown, immediate);
            }

            CurrentKey = key;
            CurrentPanel = panel;
            if (panel != null) {
                panel.Select(true);
                yield return panel.ApplySelection(_owner.IsShown, immediate);
            }

            cancellationToken.ThrowIfCancellationRequested();
        }
    }
}
