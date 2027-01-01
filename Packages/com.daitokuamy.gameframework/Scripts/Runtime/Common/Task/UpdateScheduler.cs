using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameFramework {
    /// <summary>
    /// 更新コールバックをフェーズと実行順に従って呼び出す
    /// </summary>
    public sealed class UpdateScheduler : IDisposable {
        /// <summary>
        /// 一つの更新登録とその解除を管理する
        /// </summary>
        private sealed class Registration : IDisposable {
            /// <summary>実行順</summary>
            public int Order { get; }
            /// <summary>同じ実行順の中での登録順</summary>
            public long Sequence { get; }
            /// <summary>登録中のコールバック</summary>
            public Action Callback { get; private set; }

            /// <summary>
            /// コールバックと実行順を保持する
            /// </summary>
            /// <param name="order">登録の実行順</param>
            /// <param name="sequence">同じ実行順内での登録順</param>
            /// <param name="callback">実行する更新処理</param>
            public Registration(int order, long sequence, Action callback) {
                Order = order;
                Sequence = sequence;
                Callback = callback;
            }

            /// <inheritdoc/>
            public void Dispose() => Callback = null;
        }

        /// <summary>
        /// 一つの更新フェーズの登録と実行を管理する
        /// </summary>
        private sealed class Phase {
            private readonly List<Registration> _active = new();
            private readonly List<Registration> _pending = new();
            private long _sequence;
            private bool _running;

            /// <summary>
            /// 次の実行時に反映するコールバックを登録する
            /// </summary>
            public IDisposable Register(int order, Action callback) {
                var registration = new Registration(order, _sequence++, callback);
                _pending.Add(registration);
                return registration;
            }

            /// <summary>
            /// 有効な登録を実行順に呼び出す
            /// </summary>
            public void Run() {
                if (_running) {
                    return;
                }

                if (_pending.Count > 0) {
                    _active.AddRange(_pending);
                    _pending.Clear();
                    _active.Sort(Compare);
                }

                _active.RemoveAll(registration => registration.Callback == null);
                _running = true;
                try {
                    for (var i = 0; i < _active.Count; i++) {
                        try {
                            _active[i].Callback?.Invoke();
                        }
                        catch (Exception exception) {
                            Debug.LogException(exception);
                        }
                    }
                }
                finally {
                    _running = false;
                }
            }

            /// <summary>
            /// 実行中と登録待ちのコールバックを解除する
            /// </summary>
            public void Clear() {
                foreach (var registration in _active) {
                    registration.Dispose();
                }

                foreach (var registration in _pending) {
                    registration.Dispose();
                }

                _active.Clear();
                _pending.Clear();
            }

            /// <summary>
            /// 実行順が同じときは登録順で比較する
            /// </summary>
            private int Compare(Registration left, Registration right) {
                var order = left.Order.CompareTo(right.Order);
                return order != 0 ? order : left.Sequence.CompareTo(right.Sequence);
            }
        }

        private readonly Phase _update = new();
        private readonly Phase _lateUpdate = new();
        private readonly Phase _fixedUpdate = new();
        private bool _disposed;

        /// <summary>
        /// 通常更新を登録する
        /// </summary>
        /// <param name="order">実行順</param>
        /// <param name="callback">更新処理</param>
        /// <returns>破棄すると登録を解除するハンドル</returns>
        public IDisposable RegisterUpdate(int order, Action callback) => Register(_update, order, callback);

        /// <inheritdoc cref="RegisterUpdate(int, Action)"/>
        /// <typeparam name="TOrder">実行順を表す列挙型</typeparam>
        public IDisposable RegisterUpdate<TOrder>(TOrder order, Action callback) where TOrder : Enum =>
            RegisterUpdate(Convert.ToInt32(order), callback);

        /// <summary>
        /// 後更新を登録する
        /// </summary>
        /// <param name="order">実行順</param>
        /// <param name="callback">更新処理</param>
        /// <returns>破棄すると登録を解除するハンドル</returns>
        public IDisposable RegisterLateUpdate(int order, Action callback) => Register(_lateUpdate, order, callback);

        /// <inheritdoc cref="RegisterLateUpdate(int, Action)"/>
        /// <typeparam name="TOrder">実行順を表す列挙型</typeparam>
        public IDisposable RegisterLateUpdate<TOrder>(TOrder order, Action callback) where TOrder : Enum =>
            RegisterLateUpdate(Convert.ToInt32(order), callback);

        /// <summary>
        /// 固定更新を登録する
        /// </summary>
        /// <param name="order">実行順</param>
        /// <param name="callback">更新処理</param>
        /// <returns>破棄すると登録を解除するハンドル</returns>
        public IDisposable RegisterFixedUpdate(int order, Action callback) => Register(_fixedUpdate, order, callback);

        /// <inheritdoc cref="RegisterFixedUpdate(int, Action)"/>
        /// <typeparam name="TOrder">実行順を表す列挙型</typeparam>
        public IDisposable RegisterFixedUpdate<TOrder>(TOrder order, Action callback) where TOrder : Enum =>
            RegisterFixedUpdate(Convert.ToInt32(order), callback);

        /// <summary>
        /// 通常更新を実行する
        /// </summary>
        public void Update() => _update.Run();

        /// <summary>
        /// 後更新を実行する
        /// </summary>
        public void LateUpdate() => _lateUpdate.Run();

        /// <summary>
        /// 固定更新を実行する
        /// </summary>
        public void FixedUpdate() => _fixedUpdate.Run();

        /// <inheritdoc/>
        public void Dispose() {
            _disposed = true;
            _update.Clear();
            _lateUpdate.Clear();
            _fixedUpdate.Clear();
        }

        /// <summary>
        /// 指定フェーズにコールバックを登録する
        /// </summary>
        private IDisposable Register(Phase phase, int order, Action callback) {
            if (_disposed) {
                throw new ObjectDisposedException(nameof(UpdateScheduler));
            }

            if (callback == null) {
                throw new ArgumentNullException(nameof(callback));
            }

            return phase.Register(order, callback);
        }
    }
}