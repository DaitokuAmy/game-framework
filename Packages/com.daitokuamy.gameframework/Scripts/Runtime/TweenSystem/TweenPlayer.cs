using System;
using System.Collections.Generic;

namespace GameFramework.TweenSystem {
    /// <summary>
    /// Tween再生を管理（MonoBehaviour不要/Tick駆動/Pool内蔵）
    /// </summary>
    public sealed class TweenPlayer : IDisposable {
        private enum TerminalState {
            None,
            Completed,
            Killed,
        }

        /// <summary>
        /// 再生管理用エントリ
        /// </summary>
        private struct Entry {
            /// <summary>世代</summary>
            public int Version;
            /// <summary>生存中かどうか</summary>
            public bool Alive;
            /// <summary>対象Tween</summary>
            public Tween Tween;
            /// <summary>最後に終了した世代</summary>
            public int LastTerminalVersion;
            /// <summary>最後の終了状態</summary>
            public TerminalState LastTerminalState;
        }

        private readonly TweenPoolRegistry _registry = new();

        private readonly List<Entry> _entries = new();
        private readonly List<(int Id, int Version)> _tickEntries = new();
        private readonly List<int> _playingIds = new();
        private readonly Stack<int> _freeIds = new();
        private readonly Stack<Tween> _returnStack = new();
        private readonly HashSet<Tween> _returned = new();

        private Tween _tickingTween;
        private bool _returnTickingTween;
        private bool _disposed;

        /// <inheritdoc/>
        public void Dispose() {
            if (_disposed) {
                return;
            }

            _disposed = true;

            for (var i = _playingIds.Count - 1; i >= 0; i--) {
                var id = _playingIds[i];
                if (_entries[id].Alive) {
                    _entries[id].Tween.Kill();
                    CleanupEntry(id);
                }
            }

            _playingIds.Clear();
            _freeIds.Clear();
            _entries.Clear();
            _registry.Clear();
        }

        /// <summary>
        /// Sequenceを生成
        /// </summary>
        public Sequence CreateSequence() {
            var seq = _registry.Get<Sequence>();
            seq.Setup(this);
            return seq;
        }

        /// <summary>
        /// Tweenerを生成
        /// </summary>
        /// <typeparam name="TTweener">プールから取得する Tweener の型</typeparam>
        public TTweener CreateTweener<TTweener>()
            where TTweener : Tweener, new() {
            var t = _registry.Get<TTweener>();
            return t;
        }

        /// <summary>
        /// Tweenを再生
        /// </summary>
        /// <param name="tween">再生する Tween</param>
        /// <returns>再生中の Tween を操作するハンドル</returns>
        public TweenHandle Play(Tween tween) {
            if (_disposed) {
                throw new ObjectDisposedException(nameof(TweenPlayer));
            }

            if (tween == null) {
                throw new ArgumentNullException(nameof(tween));
            }

            if (!tween.IsIdleInternal) {
                throw new InvalidOperationException("Tween is already active.");
            }

            if (tween.HasSequenceOwnerInternal) {
                throw new InvalidOperationException("Tween is already owned by a sequence.");
            }

            tween.BeginInternal();

            var id = AllocateEntry(tween);
            _playingIds.Add(id);

            var version = _entries[id].Version;
            return new TweenHandle(this, id, version);
        }

        /// <summary>
        /// 更新
        /// </summary>
        /// <param name="deltaTime">今回進める時間（秒）</param>
        public void Tick(float deltaTime) {
            if (_disposed || _tickingTween != null) {
                return;
            }

            foreach (var id in _playingIds) {
                _tickEntries.Add((id, _entries[id].Version));
            }

            try {
                for (var i = _tickEntries.Count - 1; i >= 0; i--) {
                    var (id, version) = _tickEntries[i];
                    if (!IsHandleValid(id, version)) {
                        continue;
                    }

                    var tween = _entries[id].Tween;
                    _tickingTween = tween;
                    try {
                        tween.TickInternal(deltaTime);
                    } finally {
                        _tickingTween = null;
                        if (_returnTickingTween) {
                            _returnTickingTween = false;
                            if (!_disposed) {
                                ReturnTween(tween);
                            }
                        }
                        else if (IsHandleValid(id, version) && (tween.IsKilled || (tween.IsComplete && tween.AutoKill))) {
                            RemovePlayingId(id);
                            CleanupEntry(id);
                        }
                    }
                }
            } finally {
                _tickEntries.Clear();
            }
        }

        /// <summary>
        /// Handleの有効性を判定
        /// </summary>
        /// <param name="id">再生エントリの ID</param>
        /// <param name="version">再生エントリの世代</param>
        public bool IsHandleValid(int id, int version) {
            if ((uint)id >= (uint)_entries.Count) {
                return false;
            }

            var e = _entries[id];
            return e.Alive && e.Version == version && e.Tween != null;
        }

        /// <summary>
        /// 指定Handleが完了しているかを判定
        /// </summary>
        /// <param name="id">再生エントリの ID</param>
        /// <param name="version">再生エントリの世代</param>
        public bool IsCompleted(int id, int version) {
            if ((uint)id >= (uint)_entries.Count) {
                return false;
            }

            var entry = _entries[id];
            if (entry.Alive && entry.Version == version && entry.Tween != null) {
                return entry.Tween.IsComplete;
            }

            return entry.LastTerminalVersion == version && entry.LastTerminalState == TerminalState.Completed;
        }

        /// <summary>
        /// 指定HandleのTweenをキャンセル（Kill）
        /// </summary>
        /// <param name="id">再生エントリの ID</param>
        /// <param name="version">再生エントリの世代</param>
        internal void Cancel(int id, int version) {
            if (!IsHandleValid(id, version)) {
                return;
            }

            _entries[id].Tween.Kill();
            RemovePlayingId(id);
            CleanupEntry(id);
        }

        /// <summary>
        /// 指定HandleのTweenを強制完了
        /// </summary>
        /// <param name="id">再生エントリの ID</param>
        /// <param name="version">再生エントリの世代</param>
        internal void ForceComplete(int id, int version) {
            if (!IsHandleValid(id, version)) {
                return;
            }

            var tween = _entries[id].Tween;
            tween.ForceComplete();
            if (tween.IsKilled || (tween.IsComplete && tween.AutoKill)) {
                RemovePlayingId(id);
                CleanupEntry(id);
            }
        }

        /// <summary>
        /// 再生中の全Tweenをキャンセル（Kill）
        /// </summary>
        public void CancelAll() {
            for (var i = _playingIds.Count - 1; i >= 0; i--) {
                var id = _playingIds[i];
                var entry = _entries[id];
                if (!entry.Alive) {
                    _playingIds.RemoveAt(i);
                    continue;
                }

                entry.Tween.Kill();
                _playingIds.RemoveAt(i);
                CleanupEntry(id);
            }
        }

        /// <summary>
        /// 再生中の全Tweenを強制完了
        /// </summary>
        public void ForceCompleteAll() {
            for (var i = _playingIds.Count - 1; i >= 0; i--) {
                var id = _playingIds[i];
                var entry = _entries[id];
                if (!entry.Alive) {
                    _playingIds.RemoveAt(i);
                    continue;
                }

                var tween = entry.Tween;
                tween.ForceComplete();
                if (tween.AutoKill || tween.IsKilled) {
                    _playingIds.RemoveAt(i);
                    CleanupEntry(id);
                }
            }
        }

        /// <summary>
        /// 指定HandleのTweenを一時停止
        /// </summary>
        /// <param name="id">再生エントリの ID</param>
        /// <param name="version">再生エントリの世代</param>
        public void Pause(int id, int version) {
            if (!IsHandleValid(id, version)) {
                return;
            }

            _entries[id].Tween.Pause();
        }

        /// <summary>
        /// 指定HandleのTweenを再開
        /// </summary>
        /// <param name="id">再生エントリの ID</param>
        /// <param name="version">再生エントリの世代</param>
        public void Resume(int id, int version) {
            if (!IsHandleValid(id, version)) {
                return;
            }

            _entries[id].Tween.Resume();
        }

        /// <summary>
        /// 再生エントリを確保
        /// </summary>
        /// <param name="tween">対象の Tween</param>
        private int AllocateEntry(Tween tween) {
            int id;

            if (_freeIds.Count > 0) {
                id = _freeIds.Pop();
                var e = _entries[id];
                e.Alive = true;
                e.Tween = tween;
                e.Version++;
                _entries[id] = e;
                return id;
            }

            id = _entries.Count;
            _entries.Add(new Entry { Alive = true, Tween = tween, Version = 1 });
            return id;
        }

        /// <summary>
        /// 再生中 ID 一覧から指定エントリを削除
        /// </summary>
        /// <param name="id">再生エントリの ID</param>
        private void RemovePlayingId(int id) {
            for (var i = _playingIds.Count - 1; i >= 0; i--) {
                if (_playingIds[i] == id) {
                    _playingIds.RemoveAt(i);
                    return;
                }
            }
        }

        /// <summary>
        /// 再生エントリを回収し、TweenをPoolに返却
        /// </summary>
        /// <param name="id">再生エントリの ID</param>
        private void CleanupEntry(int id) {
            var entry = _entries[id];
            if (!entry.Alive || entry.Tween == null) {
                return;
            }

            var tween = entry.Tween;
            entry.LastTerminalVersion = entry.Version;
            entry.LastTerminalState = tween.IsComplete ? TerminalState.Completed :
                tween.IsKilled ? TerminalState.Killed : TerminalState.None;

            // コールバック経由のキャンセルでもハンドルは即座に無効にし、実行中のTweenの返却だけを遅らせる。
            if (ReferenceEquals(tween, _tickingTween)) {
                _returnTickingTween = true;
            }
            else {
                ReturnTween(tween);
            }

            entry.Alive = false;
            entry.Tween = null!;
            _entries[id] = entry;

            _freeIds.Push(id);
        }

        /// <summary>
        /// TweenをPoolに返却（子→親の順）
        /// </summary>
        /// <param name="root">返却する Tween 階層のルート</param>
        private void ReturnTween(Tween root) {
            _returnStack.Push(root);

            try {
                while (_returnStack.Count > 0) {
                    var t = _returnStack.Pop();
                    if (!_returned.Add(t)) {
                        continue;
                    }

                    if (t is Sequence seq) {
                        var count = seq.GetChildCount();
                        for (var i = 0; i < count; i++) {
                            var child = seq.GetChild(i);
                            if (child != null) {
                                _returnStack.Push(child);
                            }
                        }

                        seq.ResetInternal();
                        _registry.Release(seq);
                        continue;
                    }

                    t.ResetInternal();
                    _registry.Release(t);
                }
            } finally {
                _returnStack.Clear();
                _returned.Clear();
            }
        }
    }
}
