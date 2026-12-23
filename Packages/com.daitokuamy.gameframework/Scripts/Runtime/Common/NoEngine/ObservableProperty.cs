using System;
using System.Collections.Generic;

namespace GameFramework {
    /// <summary>
    /// 現在値を保持し、値の変更を通知するプロパティ
    /// </summary>
    /// <remarks>
    /// 通知中の代入も現在値に即時反映し、変更通知は代入順に配信する
    /// </remarks>
    /// <typeparam name="T">値の型</typeparam>
    public sealed class ObservableProperty<T> : IReadOnlyObservableProperty<T> {
        /// <summary>
        /// 購読解除用ハンドル
        /// </summary>
        private sealed class Subscription : IDisposable {
            private ObservableProperty<T> _source;

            /// <summary>購読処理</summary>
            public Action<T> Listener { get; private set; }
            /// <summary>購読中か</summary>
            public bool IsActive => _source != null;

            /// <summary>
            /// コンストラクタ
            /// </summary>
            public Subscription(ObservableProperty<T> source, Action<T> listener) {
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

        private T _value;
        private bool _isNotifying;

        /// <inheritdoc/>
        public T Value {
            get => _value;
            set {
                if (EqualityComparer<T>.Default.Equals(_value, value)) {
                    return;
                }

                _value = value;
                Notify(value);
            }
        }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="initialValue">初期値</param>
        public ObservableProperty(T initialValue) {
            _value = initialValue;
        }

        /// <inheritdoc/>
        public IDisposable Subscribe(Action<T> listener) {
            if (listener == null) {
                throw new ArgumentNullException(nameof(listener));
            }

            var subscription = new Subscription(this, listener);
            _subscriptions.Add(subscription);

            try {
                listener.Invoke(_value);
            }
            catch {
                subscription.Dispose();
                throw;
            }

            return subscription;
        }

        /// <summary>
        /// 値を購読者へ通知する
        /// </summary>
        private void Notify(T value) {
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
}
