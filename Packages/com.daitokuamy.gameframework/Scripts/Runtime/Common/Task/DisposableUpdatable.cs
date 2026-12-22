using System;

namespace GameFramework {
    /// <summary>
    /// 廃棄可能Updatableの汎用基底
    /// </summary>
    public abstract class DisposableUpdatable : IDisposable {
        private IDisposable _updateRegistration;

        /// <summary>更新の有効状態</summary>
        public virtual bool IsActive => true;

        /// <summary>
        /// 更新処理をスケジューラに登録する
        /// </summary>
        /// <param name="scheduler">登録先のスケジューラ</param>
        /// <param name="order">実行順</param>
        public void RegisterUpdate(UpdateScheduler scheduler, int order) {
            var registration = scheduler.RegisterUpdate(order, UpdateIfActive);
            _updateRegistration?.Dispose();
            _updateRegistration = registration;
        }

        /// <inheritdoc/>
        public void Dispose() {
            DisposeInternal();

            _updateRegistration?.Dispose();
            _updateRegistration = null;
        }

        /// <summary>
        /// 廃棄処理(override用)
        /// </summary>
        protected virtual void DisposeInternal() {
        }

        /// <summary>
        /// 更新処理(override用)
        /// </summary>
        protected virtual void UpdateInternal() {
        }

        /// <summary>
        /// 有効な間だけ更新処理を呼び出す
        /// </summary>
        private void UpdateIfActive() {
            if (IsActive) {
                UpdateInternal();
            }
        }
    }
}