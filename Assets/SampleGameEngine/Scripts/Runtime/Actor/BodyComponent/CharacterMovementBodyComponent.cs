using System;
using GameFramework;
using GameFramework.ActorSystem;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// ActorBodyの更新でキャラクターの水平移動と縦運動を適用する
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(CharacterController))]
    public sealed class CharacterMovementBodyComponent : SerializedActorBodyComponent {
        [SerializeField, Min(0.0f), Tooltip("下向きの初期重力加速度")]
        private float _initialGravity = 9.81f;
        [SerializeField, Min(0.0f), Tooltip("停止とみなす水平速度")]
        private float _minimumMoveSpeed = 0.5f;
        [SerializeField, Min(0.01f), Tooltip("移動中の加速度")]
        private float _acceleration = 100.0f;
        [SerializeField, Min(0.01f), Tooltip("入力を離したときの減速度")]
        private float _brakingDeceleration = 10.0f;
        [SerializeField, Min(0.0f), Tooltip("移動方向への旋回速度")]
        private float _turnSpeed = 270.0f;

        private CharacterController _characterController;
        private Vector3 _moveInput;
        private Vector3 _aimDirection;
        private Vector3 _horizontalVelocity;
        private Vector3? _actionDisplacement;
        private float _moveSpeed;
        private float _gravity;
        private float _gravityScale = 1.0f;

        /// <summary>下向きの重力加速度の大きさ</summary>
        public float Gravity {
            get => _gravity;
            set {
                if (!(value >= 0.0f) || float.IsInfinity(value)) {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }

                _gravity = value;
            }
        }
        /// <summary>重力加速度に適用する倍率</summary>
        public float GravityScale {
            get => _gravityScale;
            set {
                if (!(value >= 0.0f) || float.IsInfinity(value)) {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }

                _gravityScale = value;
            }
        }
        /// <summary>上向きを正とする現在の縦速度</summary>
        public float VerticalVelocity { get; private set; }
        /// <summary>重力による加速を適用するか</summary>
        public bool IsGravityEnabled { get; set; } = true;
        /// <summary>実際の水平移動から求めたローカル速度</summary>
        public Vector3 LocalHorizontalVelocity { get; private set; }

        /// <summary>
        /// 継続水平移動に使用する入力と最大速度を設定する
        /// </summary>
        /// <param name="input">ワールド座標での水平入力</param>
        /// <param name="moveSpeed">最大水平移動速度</param>
        public void SetMoveInput(Vector3 input, float moveSpeed) {
            _moveInput = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(input, Vector3.up), 1.0f);
            _moveSpeed = moveSpeed;
        }

        /// <summary>
        /// 移動と独立した照準方向を設定する
        /// </summary>
        /// <param name="direction">ワールド方向。ゼロなら移動方向へ向く</param>
        public void SetAimDirection(Vector3 direction) => _aimDirection = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;

        /// <summary>
        /// 次の Body 更新で通常移動に代えて適用する水平移動量を指定する
        /// </summary>
        /// <param name="displacement">ワールド座標での移動量</param>
        public void SetActionDisplacement(Vector3 displacement) => _actionDisplacement = Vector3.ProjectOnPlane(displacement, Vector3.up);

        /// <summary>
        /// 水平入力と照準方向、移動速度を初期化する
        /// </summary>
        public void ResetMoveInput() {
            _actionDisplacement = null;
            _moveInput = Vector3.zero;
            _aimDirection = Vector3.zero;
            _horizontalVelocity = Vector3.zero;
            LocalHorizontalVelocity = Vector3.zero;
        }

        /// <summary>
        /// ジャンプ開始など、ゲーム側が確定した縦速度を設定する
        /// </summary>
        /// <param name="velocity">上向きを正とする縦速度</param>
        public void SetVerticalVelocity(float velocity) {
            VerticalVelocity = velocity;
        }

        /// <summary>
        /// ゲーム側からの指示で縦速度をゼロにする
        /// </summary>
        public void ResetVerticalVelocity() {
            VerticalVelocity = 0.0f;
        }

        /// <inheritdoc/>
        protected override void InitializeInternal(IScope scope) {
            _characterController = GetComponent<CharacterController>();
            Gravity = _initialGravity;
        }

        /// <inheritdoc/>
        protected override void TickInternal(float deltaTime) {
            LocalHorizontalVelocity = Vector3.zero;
            if (deltaTime <= 0.0f) {
                return;
            }

            var displacement = GetHorizontalDisplacement(deltaTime);
            var acceleration = IsGravityEnabled ? -_gravity * _gravityScale : 0.0f;
            displacement.y = (VerticalVelocity + 0.5f * acceleration * deltaTime) * deltaTime;
            VerticalVelocity += acceleration * deltaTime;
            if (displacement.sqrMagnitude <= 0.0f) {
                return;
            }

            var previousPosition = transform.position;
            var collisions = _characterController.Move(displacement);
            var hitFloor = displacement.y < 0.0f && (collisions & CollisionFlags.Below) != 0;
            var hitCeiling = displacement.y > 0.0f && (collisions & CollisionFlags.Above) != 0;
            if (hitFloor || hitCeiling) {
                ResetVerticalVelocity();
            }

            var horizontalDisplacement = transform.position - previousPosition;
            horizontalDisplacement.y = 0.0f;
            LocalHorizontalVelocity = transform.InverseTransformDirection(horizontalDisplacement / deltaTime);
        }

        /// <summary>
        /// アクションから移動量が指定されたフレームは通常の加減速と旋回を休止する
        /// </summary>
        /// <param name="deltaTime">経過秒数</param>
        private Vector3 GetHorizontalDisplacement(float deltaTime) {
            if (_actionDisplacement is Vector3 displacement) {
                _actionDisplacement = null;
                _horizontalVelocity = Vector3.zero;
                if (displacement != Vector3.zero) {
                    transform.rotation = Quaternion.LookRotation(displacement);
                }
                return displacement;
            }

            var targetVelocity = _moveInput * _moveSpeed;
            var minimumSpeedSquared = _minimumMoveSpeed * _minimumMoveSpeed;
            var isBraking = targetVelocity.sqrMagnitude <= minimumSpeedSquared;
            var speedChangeRate = isBraking ? _brakingDeceleration : _acceleration;
            _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, isBraking ? Vector3.zero : targetVelocity, speedChangeRate * deltaTime);
            if (isBraking && _horizontalVelocity.sqrMagnitude <= minimumSpeedSquared) {
                _horizontalVelocity = Vector3.zero;
            }

            if (_aimDirection != Vector3.zero) {
                transform.rotation = Quaternion.LookRotation(_aimDirection);
            }
            else if (!isBraking) {
                var targetRotation = Quaternion.LookRotation(_moveInput);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, _turnSpeed * deltaTime);
            }

            return _horizontalVelocity * deltaTime;
        }
    }
}
