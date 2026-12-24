using System;

namespace GameFramework {
    /// <summary>引数を持たないイベントの購読を提供する</summary>
    public interface IReadOnlyObservableEvent {
        /// <summary>イベントを購読する</summary>
        /// <param name="listener">イベントを受け取る処理</param>
        /// <returns>購読解除用ハンドル</returns>
        IDisposable Subscribe(Action listener);
    }

    /// <summary>引数を持たないイベントを通知する</summary>
    /// <remarks>通知中に発火したイベントは、現在の配信が終わってから発火順に配信する</remarks>
    public sealed class ObservableEvent : IReadOnlyObservableEvent {
        private readonly ObservableEvent<bool> _event = new();

        /// <inheritdoc/>
        public IDisposable Subscribe(Action listener) {
            if (listener == null) {
                throw new ArgumentNullException(nameof(listener));
            }

            return _event.Subscribe(_ => listener());
        }

        /// <summary>イベントを発火する</summary>
        public void Invoke() {
            _event.Invoke(default);
        }
    }
}
