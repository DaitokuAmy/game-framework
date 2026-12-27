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

        private CharacterController _characterController;
        private Vector2 _moveInput;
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
        /// <param name="input">右方向と前方向の入力</param>
        /// <param name="moveSpeed">最大水平移動速度</param>
        public void SetMoveInput(Vector2 input, float moveSpeed) {
            _moveInput = Vector2.ClampMagnitude(input, 1.0f);
            _moveSpeed = moveSpeed;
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

            var direction = transform.TransformDirection(new Vector3(_moveInput.x, 0.0f, _moveInput.y));
            direction.y = 0.0f;
            var displacement = direction.normalized * (_moveInput.magnitude * _moveSpeed * deltaTime);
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
    }
}
