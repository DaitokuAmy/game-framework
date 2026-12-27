using System;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// アクティブ期間のスコープを管理するActor Presenterの基底クラス
    /// </summary>
    public abstract class ActorPresenter : IActorPresenter {
        private bool _disposed;
        private DisposableScope _activeScope;

        /// <summary>アクティブ状態か</summary>
        public bool IsActive => _activeScope != null;

        /// <inheritdoc/>
        void IDisposable.Dispose() {
            if (_disposed) {
                return;
            }

            _disposed = true;
            try {
                ((IActorLifecycle)this).Deactivate();
            }
            finally {
                DisposeInternal();
            }
        }

        /// <inheritdoc/>
        void IActorPresenter.Tick(float deltaTime) {
            if (!_disposed && IsActive) {
                TickInternal(deltaTime);
            }
        }

        /// <inheritdoc/>
        void IActorPresenter.LateTick(float deltaTime) {
            if (!_disposed && IsActive) {
                LateTickInternal(deltaTime);
            }
        }

        /// <inheritdoc/>
        void IActorLifecycle.Activate() {
            if (_disposed || IsActive) {
                return;
            }

            _activeScope = new DisposableScope();
            try {
                ActivateInternal(_activeScope);
            }
            catch {
                ((IActorLifecycle)this).Deactivate();
                throw;
            }
        }

        /// <inheritdoc/>
        void IActorLifecycle.Deactivate() {
            var scope = _activeScope;
            if (scope == null) {
                return;
            }

            _activeScope = null;
            try {
                DeactivateInternal();
            }
            finally {
                scope.Dispose();
            }
        }

        /// <summary>
        /// 廃棄時処理
        /// </summary>
        protected virtual void DisposeInternal() {
        }

        /// <summary>
        /// 更新処理
        /// </summary>
        /// <param name="deltaTime">経過時間</param>
        protected virtual void TickInternal(float deltaTime) {
        }

        /// <summary>
        /// 後更新処理
        /// </summary>
        /// <param name="deltaTime">経過時間</param>
        protected virtual void LateTickInternal(float deltaTime) {
        }

        /// <summary>
        /// アクティブ時処理
        /// </summary>
        /// <param name="scope">アクティブ期間のスコープ</param>
        protected virtual void ActivateInternal(IScope scope) {
        }

        /// <summary>
        /// 非アクティブ時処理
        /// </summary>
        protected virtual void DeactivateInternal() {
        }
    }
}
