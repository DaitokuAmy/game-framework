using System;
using GameFramework;
using GameFramework.ActorSystem;
using GameFramework.PlayableSystem;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace SampleGameEngine {
    /// <summary>
    /// バトルキャラクターの移動表示とモーション再生を担当する
    /// </summary>
    public sealed partial class BattleCharacterActorView : GameFramework.ActorSystem.ActorView {
        private static readonly int SpeedXId = Animator.StringToHash("speed.x");
        private static readonly int SpeedZId = Animator.StringToHash("speed.z");
        private static readonly int SpeedId = Animator.StringToHash("speed");
        private static readonly int IsFallingId = Animator.StringToHash("is_falling");

        /// <summary>
        /// バトルキャラクターの表示に使う読み取り専用状態
        /// </summary>
        public interface IViewModel {
            /// <summary>ゲーム側が確定した空中状態</summary>
            IReadOnlyObservableProperty<bool> IsAirborne { get; }
            /// <summary>Bodyのアクティブ状態</summary>
            IReadOnlyObservableProperty<bool> IsBodyActive { get; }
        }

        private readonly BattleCharacterActorData _data;

        private MotionComponent _motionComponent;
        private CharacterMovementBodyComponent _movementComponent;
        private ActorActionPlayer _actionPlayer;
        private DisposableScope _bindingScope;
        private MotionHandle _motionLayer;
        private AnimatorControllerPlayable _locomotion;
        private float _returnBlend;
        private bool _isAirborne;
        private bool _previousApplyRootMotion;

        /// <summary>
        /// 表示に使用するキャラクターデータを設定する
        /// </summary>
        /// <param name="data">移動とジャンプのモーションデータ</param>
        public BattleCharacterActorView(BattleCharacterActorData data) {
            if (data == null || data.LocomotionController == null) {
                throw new ArgumentException("Character data must have a locomotion controller.", nameof(data));
            }

            _data = data;
        }

        /// <summary>
        /// 現在の表示状態を反映し、変更を購読する
        /// </summary>
        /// <param name="viewModel">購読する表示状態</param>
        /// <param name="scope">購読の寿命</param>
        public void Bind(IViewModel viewModel, IScope scope) {
            ClearBinding();
            var bindingScope = new DisposableScope().RegisterTo(scope);
            _bindingScope = bindingScope;
            viewModel.IsAirborne.Subscribe(SetAirborne).RegisterTo(bindingScope);
            viewModel.IsBodyActive.Subscribe(Body.SetActive).RegisterTo(bindingScope);
        }

        /// <summary>
        /// 次の更新以降に使用するローカル水平移動入力を設定する
        /// </summary>
        /// <param name="input">右方向と前方向の入力。ゼロで停止する</param>
        public void SetMoveInput(Vector2 input) {
            _movementComponent.SetMoveInput(input, _data.MoveSpeed);
        }

        /// <summary>
        /// 関連付けたActorBodyの重力加速度を設定する
        /// </summary>
        /// <param name="gravity">下向きの重力加速度の大きさ</param>
        public void SetGravity(float gravity) {
            _movementComponent.Gravity = gravity;
        }

        /// <summary>
        /// 関連付けたActorBodyの重力スケールを設定する
        /// </summary>
        /// <param name="gravityScale">重力加速度に適用する倍率</param>
        public void SetGravityScale(float gravityScale) {
            _movementComponent.GravityScale = gravityScale;
        }

        /// <summary>
        /// ジャンプの表示を再生する
        /// </summary>
        public ActionHandle PlayJumpAsync() {
            return PlayClipAsync<JumpState>(_data.JumpAction);
        }

        /// <summary>
        /// 指定された射撃クリップを再生する
        /// </summary>
        public ActionHandle PlayShootAsync() {
            return PlayClipAsync<ShootState>(_data.ShootAction);
        }

        /// <inheritdoc/>
        protected override void AttachInternal() {
            base.AttachInternal();
            _motionComponent = Body.GetComponent<MotionComponent>();
            _movementComponent = Body.GetBodyComponent<CharacterMovementBodyComponent>();
            if (_motionComponent == null || _movementComponent == null) {
                throw new InvalidOperationException("BattleCharacterActorView requires MotionComponent and CharacterMovementBodyComponent on the ActorBody root.");
            }

            _previousApplyRootMotion = _motionComponent.Animator.applyRootMotion;
            _motionComponent.Animator.applyRootMotion = false;
        }

        /// <inheritdoc/>
        protected override void DetachInternal() {
            ClearBinding();
            _movementComponent?.SetMoveInput(Vector2.zero, 0.0f);
            if (_motionComponent != null && _motionComponent.Animator != null) {
                _motionComponent.Animator.applyRootMotion = _previousApplyRootMotion;
            }

            _motionComponent = null;
            _movementComponent = null;
            base.DetachInternal();
        }

        /// <inheritdoc/>
        protected override void ActivateInternal(IScope scope) {
            base.ActivateInternal(scope);
            _motionLayer = _motionComponent.CreateExtensionLayer();
            _actionPlayer = new ActorActionPlayer();
            _actionPlayer.RegisterBaseState(new LocomotionState(this));
            _actionPlayer.RegisterActionState(new JumpState(this));
            _actionPlayer.RegisterActionState(new ShootState(this));
            _actionPlayer.SetBase<LocomotionState>();
        }

        /// <inheritdoc/>
        protected override void DeactivateInternal() {
            ClearBinding();
            _movementComponent?.SetMoveInput(Vector2.zero, 0.0f);
            _returnBlend = 0.0f;
            var player = _actionPlayer;
            _actionPlayer = null;
            _motionLayer.Dispose();
            _motionLayer = default;
            player?.Dispose();
            base.DeactivateInternal();
        }

        /// <inheritdoc/>
        protected override void DisposeInternal() {
            ClearBinding();
            base.DisposeInternal();
        }

        /// <inheritdoc/>
        protected override void TickInternal(float deltaTime) {
            base.TickInternal(deltaTime);
            _actionPlayer.Tick(deltaTime);
        }

        /// <summary>
        /// 指定されたクリップの再生を開始する
        /// </summary>
        /// <param name="action">クリップとブレンド設定</param>
        /// <typeparam name="TState">再生するActionのState型</typeparam>
        private ActionHandle PlayClipAsync<TState>(BattleCharacterActorData.ClipActionInfo action)
            where TState : ClipState {
            if (_actionPlayer == null) {
                throw new InvalidOperationException("The view must be active before playing a clip.");
            }

            if (action?.Clip == null) {
                throw new ArgumentException("A clip is required.", nameof(action));
            }

            return _actionPlayer.PlayActionAsync<TState, BattleCharacterActorData.ClipActionInfo>(action);
        }

        /// <summary>
        /// ViewModelの購読を解除する
        /// </summary>
        private void ClearBinding() {
            _bindingScope?.Dispose();
            _bindingScope = null;
            _isAirborne = false;
        }

        /// <summary>
        /// ゲーム側の空中状態を表示へ反映する
        /// </summary>
        /// <param name="isAirborne">ゲーム側が確定した空中状態</param>
        private void SetAirborne(bool isAirborne) {
            _isAirborne = isAirborne;
            if (_locomotion.IsValid()) {
                _locomotion.SetBool(IsFallingId, isAirborne);
            }
        }

        /// <summary>
        /// 最新の移動結果と空中状態を基礎モーションへ反映する
        /// </summary>
        private void ApplyLocomotionParameters() {
            var localVelocity = _movementComponent.LocalHorizontalVelocity;
            _locomotion.SetFloat(SpeedXId, localVelocity.x);
            _locomotion.SetFloat(SpeedZId, localVelocity.z);
            _locomotion.SetFloat(SpeedId, localVelocity.magnitude);
            _locomotion.SetBool(IsFallingId, _isAirborne);
        }
    }
}
