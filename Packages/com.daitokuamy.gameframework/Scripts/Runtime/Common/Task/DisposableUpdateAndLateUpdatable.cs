using System;

namespace GameFramework {
    /// <summary>
    /// Update/LateUpdate実装基底クラス
    /// </summary>
    public abstract class DisposableUpdateAndLateUpdatable : IDisposable {
        private IDisposable _updateRegistration;
        private IDisposable _lateUpdateRegistration;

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

        /// <summary>
        /// 更新処理をスケジューラに登録する
        /// </summary>
        /// <param name="scheduler">登録先のスケジューラ</param>
        /// <param name="order">実行順</param>
        public void RegisterLateUpdate(UpdateScheduler scheduler, int order) {
            var registration = scheduler.RegisterLateUpdate(order, LateUpdateIfActive);
            _lateUpdateRegistration?.Dispose();
            _lateUpdateRegistration = registration;
        }

        /// <inheritdoc/>
        public void Dispose() {
            DisposeInternal();

            _updateRegistration?.Dispose();
            _updateRegistration = null;
            _lateUpdateRegistration?.Dispose();
            _lateUpdateRegistration = null;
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
        /// 後更新処理(override用)
        /// </summary>
        protected virtual void LateUpdateInternal() {
        }

        /// <summary>
        /// 有効な間だけ更新処理を呼び出す
        /// </summary>
        private void UpdateIfActive() {
            if (IsActive) {
                UpdateInternal();
            }
        }

        /// <summary>
        /// 有効な間だけ更新処理を呼び出す
        /// </summary>
        private void LateUpdateIfActive() {
            if (IsActive) {
                LateUpdateInternal();
            }
        }
    }
}