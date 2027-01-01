using System;

namespace GameFramework {
    /// <summary>
    /// FixedUpdate実装基底クラス
    /// </summary>
    public abstract class DisposableFixedUpdatable : IDisposable {
        private IDisposable _fixedUpdateRegistration;

        /// <summary>更新の有効状態</summary>
        public virtual bool IsActive => true;

        /// <summary>
        /// 更新処理をスケジューラに登録する
        /// </summary>
        /// <param name="scheduler">登録先のスケジューラ</param>
        /// <param name="order">実行順</param>
        public void RegisterFixedUpdate(UpdateScheduler scheduler, int order) {
            var registration = scheduler.RegisterFixedUpdate(order, FixedUpdateIfActive);
            _fixedUpdateRegistration?.Dispose();
            _fixedUpdateRegistration = registration;
        }

        /// <inheritdoc/>
        public void Dispose() {
            DisposeInternal();

            _fixedUpdateRegistration?.Dispose();
            _fixedUpdateRegistration = null;
        }

        /// <summary>
        /// 廃棄処理(override用)
        /// </summary>
        protected virtual void DisposeInternal() {
        }

        /// <summary>
        /// 後更新処理(override用)
        /// </summary>
        protected virtual void FixedUpdateInternal() {
        }

        /// <summary>
        /// 有効な間だけ更新処理を呼び出す
        /// </summary>
        private void FixedUpdateIfActive() {
            if (IsActive) {
                FixedUpdateInternal();
            }
        }
    }
}