using System;
using System.Collections.Generic;
using System.Threading;

namespace GameFramework {
    /// <summary>
    /// キーごとに処理の多重実行を防止するクラス
    /// </summary>
    public sealed class ExecutionGate<TKey> {
        /// <summary>
        /// 実行権を解放するハンドル
        /// </summary>
        private sealed class Handle : IDisposable {
            private readonly TKey _key;

            private ExecutionGate<TKey> _gate;

            /// <summary>
            /// コンストラクタ
            /// </summary>
            public Handle(ExecutionGate<TKey> gate, TKey key) {
                _gate = gate;
                _key = key;
            }

            /// <inheritdoc/>
            public void Dispose() {
                var gate = Interlocked.Exchange(ref _gate, null);
                gate?.Exit(_key);
            }
        }

        private readonly HashSet<TKey> _enteredKeys = new();
        private readonly object _syncRoot = new();

        /// <summary>
        /// 指定したキーの処理が実行中かどうかを取得する
        /// </summary>
        public bool IsEntered(TKey key) {
            lock (_syncRoot) {
                return _enteredKeys.Contains(key);
            }
        }

        /// <summary>
        /// 指定したキーの実行権の取得を試みる
        /// </summary>
        public bool TryEnter(TKey key, out IDisposable handle) {
            lock (_syncRoot) {
                if (!_enteredKeys.Add(key)) {
                    handle = null;
                    return false;
                }
            }

            handle = new Handle(this, key);
            return true;
        }

        /// <summary>
        /// 指定したキーの実行権を解放する
        /// </summary>
        private void Exit(TKey key) {
            lock (_syncRoot) {
                _enteredKeys.Remove(key);
            }
        }
    }
}
