using System;
using System.Collections.Generic;

namespace GameFramework {
    /// <summary>
    /// 現在値を保持せず、発火した値を購読者へ通知するイベント
    /// </summary>
    /// <remarks>通知中に発火したイベントは、現在の配信が終わってから発火順に配信する</remarks>
    /// <typeparam name="T">通知値の型</typeparam>
    public sealed class ObservableEvent<T> : IReadOnlyObservableEvent<T> {
        /// <summary>
        /// 購読解除用ハンドル
        /// </summary>
        private sealed class Subscription : IDisposable {
            private ObservableEvent<T> _source;

            /// <summary>購読処理</summary>
            public Action<T> Listener { get; private set; }
            /// <summary>購読中か</summary>
            public bool IsActive => _source != null;

            /// <summary>
            /// コンストラクタ
            /// </summary>
            public Subscription(ObservableEvent<T> source, Action<T> listener) {
                _source = source;
                Listener = listener;
            }

            /// <inheritdoc/>
            public void Dispose() {
                var source = _source;
                if (source == null) {
                    return;
                }

                _source = null;
                Listener = null;
                source.Unsubscribe(this);
            }
        }

        private readonly List<Subscription> _subscriptions = new();
        private readonly Queue<T> _pendingValues = new();

        private bool _isNotifying;

        /// <inheritdoc/>
        public IDisposable Subscribe(Action<T> listener) {
            if (listener == null) {
                throw new ArgumentNullException(nameof(listener));
            }

            var subscription = new Subscription(this, listener);
            _subscriptions.Add(subscription);
            return subscription;
        }

        /// <summary>
        /// イベントを発火する
        /// </summary>
        /// <param name="value">通知値</param>
        public void Invoke(T value) {
            _pendingValues.Enqueue(value);
            if (_isNotifying) {
                return;
            }

            _isNotifying = true;
            try {
                while (_pendingValues.Count > 0) {
                    var pendingValue = _pendingValues.Dequeue();
                    var count = _subscriptions.Count;
                    for (var i = 0; i < count; i++) {
                        var subscription = _subscriptions[i];
                        if (subscription.IsActive) {
                            subscription.Listener.Invoke(pendingValue);
                        }
                    }
                }
            }
            catch {
                // 配信に失敗したときは保留通知を次回に持ち越さない
                _pendingValues.Clear();
                throw;
            }
            finally {
                _isNotifying = false;
                RemoveInactiveSubscriptions();
            }
        }

        /// <summary>
        /// 購読を解除する
        /// </summary>
        private void Unsubscribe(Subscription subscription) {
            if (!_isNotifying) {
                _subscriptions.Remove(subscription);
            }
        }

        /// <summary>
        /// 解除済みの購読を削除する
        /// </summary>
        private void RemoveInactiveSubscriptions() {
            for (var i = _subscriptions.Count - 1; i >= 0; i--) {
                if (!_subscriptions[i].IsActive) {
                    _subscriptions.RemoveAt(i);
                }
            }
        }
    }

    /// <summary>
    /// 2 個の値を購読者へ通知するイベント
    /// </summary>
    /// <remarks>通知中に発火したイベントは、現在の配信が終わってから発火順に配信する</remarks>
    /// <typeparam name="T1">1 番目の通知値の型</typeparam>
    /// <typeparam name="T2">2 番目の通知値の型</typeparam>
    public sealed class ObservableEvent<T1, T2> : IReadOnlyObservableEvent<T1, T2> {
        private readonly ObservableEvent<(T1, T2)> _event = new();

        /// <inheritdoc/>
        public IDisposable Subscribe(Action<T1, T2> listener) {
            if (listener == null) {
                throw new ArgumentNullException(nameof(listener));
            }

            return _event.Subscribe(values => listener(values.Item1, values.Item2));
        }

        /// <summary>
        /// イベントを発火する
        /// </summary>
        /// <param name="value1">1 番目の通知値</param>
        /// <param name="value2">2 番目の通知値</param>
        public void Invoke(T1 value1, T2 value2) {
            _event.Invoke((value1, value2));
        }
    }

    /// <summary>
    /// 3 個の値を購読者へ通知するイベント
    /// </summary>
    /// <remarks>通知中に発火したイベントは、現在の配信が終わってから発火順に配信する</remarks>
    /// <typeparam name="T1">1 番目の通知値の型</typeparam>
    /// <typeparam name="T2">2 番目の通知値の型</typeparam>
    /// <typeparam name="T3">3 番目の通知値の型</typeparam>
    public sealed class ObservableEvent<T1, T2, T3> : IReadOnlyObservableEvent<T1, T2, T3> {
        private readonly ObservableEvent<(T1, T2, T3)> _event = new();

        /// <inheritdoc/>
        public IDisposable Subscribe(Action<T1, T2, T3> listener) {
            if (listener == null) {
                throw new ArgumentNullException(nameof(listener));
            }

            return _event.Subscribe(values => listener(values.Item1, values.Item2, values.Item3));
        }

        /// <summary>
        /// イベントを発火する
        /// </summary>
        /// <param name="value1">1 番目の通知値</param>
        /// <param name="value2">2 番目の通知値</param>
        /// <param name="value3">3 番目の通知値</param>
        public void Invoke(T1 value1, T2 value2, T3 value3) {
            _event.Invoke((value1, value2, value3));
        }
    }

    /// <summary>
    /// 4 個の値を購読者へ通知するイベント
    /// </summary>
    /// <remarks>通知中に発火したイベントは、現在の配信が終わってから発火順に配信する</remarks>
    /// <typeparam name="T1">1 番目の通知値の型</typeparam>
    /// <typeparam name="T2">2 番目の通知値の型</typeparam>
    /// <typeparam name="T3">3 番目の通知値の型</typeparam>
    /// <typeparam name="T4">4 番目の通知値の型</typeparam>
    public sealed class ObservableEvent<T1, T2, T3, T4> : IReadOnlyObservableEvent<T1, T2, T3, T4> {
        private readonly ObservableEvent<(T1, T2, T3, T4)> _event = new();

        /// <inheritdoc/>
        public IDisposable Subscribe(Action<T1, T2, T3, T4> listener) {
            if (listener == null) {
                throw new ArgumentNullException(nameof(listener));
            }

            return _event.Subscribe(values => listener(values.Item1, values.Item2, values.Item3, values.Item4));
        }

        /// <summary>
        /// イベントを発火する
        /// </summary>
        /// <param name="value1">1 番目の通知値</param>
        /// <param name="value2">2 番目の通知値</param>
        /// <param name="value3">3 番目の通知値</param>
        /// <param name="value4">4 番目の通知値</param>
        public void Invoke(T1 value1, T2 value2, T3 value3, T4 value4) {
            _event.Invoke((value1, value2, value3, value4));
        }
    }

    /// <summary>
    /// 5 個の値を購読者へ通知するイベント
    /// </summary>
    /// <remarks>通知中に発火したイベントは、現在の配信が終わってから発火順に配信する</remarks>
    /// <typeparam name="T1">1 番目の通知値の型</typeparam>
    /// <typeparam name="T2">2 番目の通知値の型</typeparam>
    /// <typeparam name="T3">3 番目の通知値の型</typeparam>
    /// <typeparam name="T4">4 番目の通知値の型</typeparam>
    /// <typeparam name="T5">5 番目の通知値の型</typeparam>
    public sealed class ObservableEvent<T1, T2, T3, T4, T5> : IReadOnlyObservableEvent<T1, T2, T3, T4, T5> {
        private readonly ObservableEvent<(T1, T2, T3, T4, T5)> _event = new();

        /// <inheritdoc/>
        public IDisposable Subscribe(Action<T1, T2, T3, T4, T5> listener) {
            if (listener == null) {
                throw new ArgumentNullException(nameof(listener));
            }

            return _event.Subscribe(values => listener(values.Item1, values.Item2, values.Item3, values.Item4, values.Item5));
        }

        /// <summary>
        /// イベントを発火する
        /// </summary>
        /// <param name="value1">1 番目の通知値</param>
        /// <param name="value2">2 番目の通知値</param>
        /// <param name="value3">3 番目の通知値</param>
        /// <param name="value4">4 番目の通知値</param>
        /// <param name="value5">5 番目の通知値</param>
        public void Invoke(T1 value1, T2 value2, T3 value3, T4 value4, T5 value5) {
            _event.Invoke((value1, value2, value3, value4, value5));
        }
    }
}
