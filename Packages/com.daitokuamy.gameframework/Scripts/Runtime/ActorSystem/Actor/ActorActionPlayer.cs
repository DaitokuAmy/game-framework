using System;
using System.Collections.Generic;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// 外部から指定されたBaseとActionの表示を切り替える
    /// </summary>
    /// <remarks>Stateのフックは同期で実行する。フックは例外を送出せず、Playerを操作せずに処理を終えること。終了を待つ処理は切り替え完了後にPlayerを操作できる。</remarks>
    public sealed class ActorActionPlayer : IDisposable {
        /// <summary>
        /// Stateのフック実行中の再入を防ぐ
        /// </summary>
        private readonly struct TransitionScope : IDisposable {
            private readonly ActorActionPlayer _player;

            /// <summary>
            /// 遷移を開始する
            /// </summary>
            /// <param name="player">操作対象のPlayer</param>
            public TransitionScope(ActorActionPlayer player) {
                _player = player;
                _player._transitioning = true;
            }

            /// <inheritdoc/>
            public void Dispose() {
                _player._transitioning = false;
            }
        }

        private readonly Dictionary<Type, IBaseState> _baseStates = new();
        private readonly Dictionary<Type, IActionState> _actionStates = new();

        private IBaseState _requestedBase;
        private IBaseState _activeBase;
        private IActionState _activeAction;
        private ActionHandle _activeHandle;
        private bool _transitioning;
        private bool _disposed;

        /// <summary>
        /// Stateを終了し、再生の待機を解除する
        /// </summary>
        public void Dispose() {
            if (_disposed) {
                return;
            }

            ActionHandle handle;
            using (BeginTransition()) {
                _disposed = true;
                handle = _activeHandle;
                _activeHandle = null;
                _requestedBase = null;
                _baseStates.Clear();
                _actionStates.Clear();
                ExitAction(ActionPlaybackResult.Disposed);
                ExitBase();
            }

            handle?.Complete(ActionPlaybackResult.Disposed);
        }

        /// <summary>
        /// Baseを型で登録する
        /// </summary>
        /// <param name="state">表示状態の実装</param>
        public void RegisterBaseState<TState>(TState state) where TState : class, IBaseState {
            using var transition = BeginTransition();
            _baseStates.Add(typeof(TState), state ?? throw new ArgumentNullException(nameof(state)));
        }

        /// <summary>
        /// Actionを型で登録する
        /// </summary>
        /// <param name="state">アクション表示の実装</param>
        public void RegisterActionState<TState>(TState state) where TState : class, IActionState {
            using var transition = BeginTransition();
            _actionStates.Add(typeof(TState), state ?? throw new ArgumentNullException(nameof(state)));
        }

        /// <summary>
        /// 使用するBaseを指定する。Actionの再生中は指定を保留する
        /// </summary>
        public void SetBase<TState>() where TState : class, IBaseState {
            using var transition = BeginTransition();
            _requestedBase = _baseStates[typeof(TState)];
            if (_activeAction == null) {
                ApplyBase();
            }
        }

        /// <summary>
        /// 引数なしでActionを開始する
        /// </summary>
        public ActionHandle PlayActionAsync<TState>() where TState : class, IParameterlessActionState {
            return PlayActionAsync<TState, ValueTuple>(default);
        }

        /// <summary>
        /// 引数を渡してActionを開始する
        /// </summary>
        /// <param name="args">今回の表示に使う引数</param>
        public ActionHandle PlayActionAsync<TState, TArgs>(TArgs args) where TState : class, IActionState<TArgs> {
            var handle = new ActionHandle();
            ActionHandle previousHandle;
            using (BeginTransition()) {
                var state = (TState)_actionStates[typeof(TState)];
                previousHandle = _activeHandle;
                _activeHandle = null;
                ExitAction(ActionPlaybackResult.Replaced);
                ExitBase();
                state.Enter(args);
                _activeAction = state;
                _activeHandle = handle;
            }

            previousHandle?.Complete(ActionPlaybackResult.Replaced);

            return handle;
        }

        /// <summary>
        /// 現在のActionを終了して最新のBaseを適用する
        /// </summary>
        public void CancelAction() {
            ActionHandle handle = null;
            using (BeginTransition()) {
                if (_activeAction != null) {
                    handle = _activeHandle;
                    FinishAction(ActionPlaybackResult.Canceled);
                }
            }

            handle?.Complete(ActionPlaybackResult.Canceled);
        }

        /// <summary>
        /// 現在の表示を更新する
        /// </summary>
        /// <param name="deltaTime">表示の経過時間</param>
        public void Tick(float deltaTime) {
            ActionHandle handle = null;
            using (BeginTransition()) {
                if (_activeAction == null) {
                    _activeBase?.Tick(deltaTime);
                }
                else if (_activeAction.Tick(deltaTime)) {
                    handle = _activeHandle;
                    FinishAction(ActionPlaybackResult.Completed);
                }
            }

            handle?.Complete(ActionPlaybackResult.Completed);
        }

        /// <summary>
        /// Stateのフックを実行できる状態か確認する
        /// </summary>
        private TransitionScope BeginTransition() {
            if (_disposed) {
                throw new ObjectDisposedException(nameof(ActorActionPlayer));
            }

            if (_transitioning) {
                throw new InvalidOperationException("Cannot operate the player from a state hook.");
            }

            return new TransitionScope(this);
        }

        /// <summary>
        /// Actionを終了して最新のBaseを適用する
        /// </summary>
        /// <param name="result">再生の終了理由</param>
        private void FinishAction(ActionPlaybackResult result) {
            _activeHandle = null;
            ExitAction(result);
            ApplyBase();
        }

        /// <summary>
        /// 最後に指定されたBaseを適用する
        /// </summary>
        private void ApplyBase() {
            if (ReferenceEquals(_activeBase, _requestedBase)) {
                return;
            }

            ExitBase();
            _requestedBase?.Enter();
            _activeBase = _requestedBase;
        }

        /// <summary>
        /// 現在のBaseを終了する
        /// </summary>
        private void ExitBase() {
            var state = _activeBase;
            _activeBase = null;
            state?.Exit();
        }

        /// <summary>
        /// 現在のActionを終了する
        /// </summary>
        /// <param name="result">再生の終了理由</param>
        private void ExitAction(ActionPlaybackResult result) {
            var state = _activeAction;
            _activeAction = null;
            state?.Exit(result);
        }
    }
}
