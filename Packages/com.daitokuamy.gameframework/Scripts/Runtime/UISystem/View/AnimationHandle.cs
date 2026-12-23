using System;
using System.Collections;

namespace GameFramework.UISystem {
    /// <summary>
    /// アニメーション用ハンドル
    /// </summary>
    public struct AnimationHandle : IEnumerator {
        private readonly AnimationStatus _animationStatus;

        /// <summary>アニメーション完了しているか</summary>
        public bool IsDone => _animationStatus == null || _animationStatus.IsDone;
        /// <summary>エラー終了している場合、エラーの内容</summary>
        public Exception Exception => _animationStatus?.Exception;

        /// <summary>未使用</summary>
        object IEnumerator.Current => null;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        internal AnimationHandle(AnimationStatus animationStatus) {
            _animationStatus = animationStatus;
        }

        /// <inheritdoc/>
        bool IEnumerator.MoveNext() {
            return !IsDone;
        }

        /// <inheritdoc/>
        void IEnumerator.Reset() {
        }
    }

    /// <summary>
    /// アニメーション状態管理用
    /// </summary>
    internal class AnimationStatus {
        public bool IsDone { get; private set; }
        public Exception Exception { get; private set; }

        /// <summary>
        /// 成功
        /// </summary>
        public void Complete() {
            IsDone = true;
            Exception = null;
        }

        /// <summary>
        /// 失敗
        /// </summary>
        public void Abort(Exception exception) {
            IsDone = true;
            Exception = exception;
        }
    }
}
