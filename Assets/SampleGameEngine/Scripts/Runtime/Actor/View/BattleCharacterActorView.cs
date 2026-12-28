using System;
using ActionSequencer;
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
        /// <summary>走行クリップの基準速度</summary>
        private const float ReferenceStrideSpeed = 4.0f;
        /// <summary>衝突時の微小な変位を除外する水平速度</summary>
        private const float MinimumActualSpeed = 0.05f;

        private static readonly int MoveXId = Animator.StringToHash("MoveX");
        private static readonly int MoveZId = Animator.StringToHash("MoveZ");
        private static readonly int StrideRateId = Animator.StringToHash("StrideRate");
        private static readonly int IsMovingId = Animator.StringToHash("IsMoving");
        private static readonly int IsFallingId = Animator.StringToHash("IsFalling");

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
        private readonly SequencePlayer _sequencePlayer = new();

        private MotionComponent _motionComponent;
        private CharacterMovementBodyComponent _movementComponent;
        private ActorActionPlayer _actionPlayer;
        private ActorActionPlayer _weaponPlayer;
        private ActorActionPlayer _reactionPlayer;
        private ResultState _resultState;
        private ReloadState _reloadState;
        private DisposableScope _bindingScope;
        private MotionHandle _motionLayer;
        private MotionHandle _weaponLayer;
        private MotionHandle _reactionLayer;
        private AnimatorControllerPlayable _locomotion;
        private float _returnBlend;
        private bool _isAirborne;
        private bool _previousApplyRootMotion;

        /// <summary>Body に適用されている鉛直速度</summary>
        public float VerticalVelocity => _movementComponent.VerticalVelocity;
        /// <summary>アクションシーケンスの通知を購読するためのプレイヤー</summary>
        public IReadOnlySequencePlayer SequencePlayer => _sequencePlayer;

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
            viewModel.IsBodyActive.Subscribe(SetBodyActive).RegisterTo(bindingScope);
        }

        /// <summary>
        /// 次の更新以降に使用するワールド座標での水平移動入力を設定する
        /// </summary>
        /// <param name="input">ワールド座標での水平入力。ゼロで減速して停止する</param>
        public void SetMoveInput(Vector3 input) {
            _movementComponent.SetMoveInput(input, _data.MoveSpeed);
        }

        /// <summary>
        /// 移動入力と独立した照準方向を設定する
        /// </summary>
        /// <param name="direction">ワールド方向</param>
        public void SetAimDirection(Vector3 direction) => _movementComponent.SetAimDirection(direction);

        /// <summary>
        /// 関連付けたActorBodyに鉛直速度を設定する
        /// </summary>
        /// <param name="velocity">上向きを正とする鉛直速度</param>
        public void SetVerticalVelocity(float velocity) => _movementComponent.SetVerticalVelocity(velocity);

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
        /// 全身の回避クリップを再生する
        /// </summary>
        /// <param name="travel">ワールド座標での水平移動量</param>
        /// <param name="duration">回避動作の秒数</param>
        public ActionHandle PlayDodgeRollAsync(Vector3 travel, float duration) {
            return _actionPlayer.PlayActionAsync<DodgeRollState, (Vector3, float)>((travel, duration));
        }

        /// <summary>
        /// 指定された射撃クリップを再生する
        /// </summary>
        public ActionHandle PlayShootAsync() {
            return _weaponPlayer.PlayActionAsync<ShootState, BattleCharacterActorData.ClipActionInfo>(_data.ShootAction);
        }

        /// <summary>
        /// 射撃に割り込み、装填時間に合わせて上半身のクリップを再生する
        /// </summary>
        /// <param name="duration">装填時間（秒）</param>
        public ActionHandle PlayReloadAsync(float duration) {
            return _weaponPlayer.PlayActionAsync<ReloadState, float>(duration);
        }

        /// <summary>
        /// 装填の完了やウェーブ間の補給を装填ステートへ伝える
        /// </summary>
        public void EndReload() => _reloadState.Finish();

        /// <summary>
        /// 武器操作とは独立したレイヤーで被弾の反動を再生する
        /// </summary>
        public ActionHandle PlayHitReactionAsync() => _reactionPlayer.PlayActionAsync<HitReactionState>();

        /// <summary>
        /// 倒れ込みから拘束中のループを再生する
        /// </summary>
        public void PlayRestraint() {
            _reactionPlayer.CancelAction();
            _weaponPlayer.CancelAction();
            _actionPlayer.PlayActionAsync<RestraintState>();
        }

        /// <summary>
        /// 拘束を起き上がりに差し替える
        /// </summary>
        public ActionHandle PlayRestraintReleaseAsync() => PlayClipAsync<RestraintReleaseState>(_data.RestraintReleaseAction);

        /// <summary>
        /// 武器操作と被弾、ジャンプを終了し、決着時の姿勢に切り替える
        /// </summary>
        /// <param name="won">防衛に成功したか</param>
        public void ShowResult(bool won) {
            _reactionPlayer.CancelAction();
            _weaponPlayer.CancelAction();
            _resultState.Motion = won ? _data.VictoryMotion : _data.DefeatMotion;
            _actionPlayer.SetBase<ResultState>();
            _actionPlayer.CancelAction();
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
            _movementComponent?.ResetMoveInput();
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
            _weaponLayer = _motionComponent.CreateExtensionLayer(additive: true, avatarMask: _data.UpperBodyMask);
            _reactionLayer = _motionComponent.CreateExtensionLayer(additive: true, avatarMask: _data.UpperBodyMask);
            _actionPlayer = new ActorActionPlayer();
            _actionPlayer.RegisterBaseState(new LocomotionState(this));
            _resultState = new ResultState(this);
            _actionPlayer.RegisterBaseState(_resultState);
            _actionPlayer.RegisterActionState(new JumpState(this));
            _actionPlayer.RegisterActionState(new DodgeRollState(this));
            _actionPlayer.RegisterActionState(new RestraintState(this));
            _actionPlayer.RegisterActionState(new RestraintReleaseState(this));
            _actionPlayer.SetBase<LocomotionState>();
            _weaponPlayer = new ActorActionPlayer();
            _weaponPlayer.RegisterActionState(new ShootState(this));
            _reloadState = new ReloadState(this);
            _weaponPlayer.RegisterActionState(_reloadState);
            _reactionPlayer = new ActorActionPlayer();
            _reactionPlayer.RegisterActionState(new HitReactionState(this));
        }

        /// <inheritdoc/>
        protected override void DeactivateInternal() {
            ClearBinding();
            _movementComponent?.ResetMoveInput();
            _returnBlend = 0.0f;
            var player = _actionPlayer;
            _actionPlayer = null;
            _resultState = null;
            _reloadState = null;
            player?.Dispose();
            _reactionPlayer?.Dispose();
            _reactionPlayer = null;
            _reactionLayer.Dispose();
            _reactionLayer = default;
            _weaponPlayer?.Dispose();
            _weaponPlayer = null;
            _weaponLayer.Dispose();
            _weaponLayer = default;
            _motionLayer.Dispose();
            _motionLayer = default;
            _sequencePlayer.StopAll();
            base.DeactivateInternal();
        }

        /// <inheritdoc/>
        protected override void DisposeInternal() {
            ClearBinding();
            _sequencePlayer.Dispose();
            base.DisposeInternal();
        }

        /// <inheritdoc/>
        protected override void TickInternal(float deltaTime) {
            base.TickInternal(deltaTime);
            _sequencePlayer.Update(deltaTime);
            _actionPlayer.Tick(deltaTime);
            _weaponPlayer.Tick(deltaTime);
            _reactionPlayer.Tick(deltaTime);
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
        /// Bodyの有効状態を反映し、無効化時に移動入力を初期化する
        /// </summary>
        /// <param name="active">Bodyを有効にする場合はtrue</param>
        private void SetBodyActive(bool active) {
            if (!active) {
                _movementComponent?.ResetMoveInput();
            }

            Body.SetActive(active);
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
            var planarVelocity = new Vector2(localVelocity.x, localVelocity.z);
            var isMoving = planarVelocity.sqrMagnitude >= MinimumActualSpeed * MinimumActualSpeed;
            var directionalSpeed = isMoving ? Mathf.Abs(planarVelocity.x) + Mathf.Abs(planarVelocity.y) : 0.0f;
            if (isMoving) {
                var blendDirection = planarVelocity / directionalSpeed;
                _locomotion.SetFloat(MoveXId, blendDirection.x);
                _locomotion.SetFloat(MoveZId, blendDirection.y);
            }

            _locomotion.SetFloat(StrideRateId, directionalSpeed / ReferenceStrideSpeed);
            _locomotion.SetBool(IsMovingId, isMoving);
            _locomotion.SetBool(IsFallingId, _isAirborne);
        }
    }
}
