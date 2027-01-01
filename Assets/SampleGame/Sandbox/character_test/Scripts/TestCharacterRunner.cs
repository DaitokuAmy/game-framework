using UnityEngine;
using UnityEngine.InputSystem;

namespace SampleGame.Test {
    /// <summary>
    /// 検証シーンでキャラクターの走行、ジャンプ、射撃を操作するコンポーネント
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Animator), typeof(CharacterController))]
    public sealed class TestCharacterRunner : MonoBehaviour {
        /// <summary>走行クリップの接地足から計測した基準速度（m/s）</summary>
        private const float ReferenceStrideSpeed = 4.0f;
        /// <summary>ジャンプ方向として採用する最低水平速度（m/s）</summary>
        private const float MinimumJumpDirectionSpeed = 0.2f;
        /// <summary>足元の床を探すときの足より上の距離（m）</summary>
        private const float FootProbeHeight = 0.30f;
        /// <summary>足元の床を探す上下方向の範囲（m）</summary>
        private const float FootProbeDistance = 0.75f;
        /// <summary>足裏の高さを補正できる最大距離（m）</summary>
        private const float MaximumFootHeightCorrection = 0.28f;
        /// <summary>左右の足の高低差に応じて腰を下げる上限（m）</summary>
        private const float MaximumPelvisDrop = 0.16f;
        /// <summary>足裏と腰の補正を床に追従させる時間（秒）</summary>
        private const float GroundingSmoothingTime = 0.045f;
        /// <summary>高さ1mのジャンプの滞空時間（秒）</summary>
        private const float JumpDuration = 0.85f;
        /// <summary>ジャンプの鉛直加速度（m/s²）</summary>
        private const float Gravity = 8.0f / (JumpDuration * JumpDuration);
        /// <summary>移動中に接地を維持する下向き速度（m/s）</summary>
        private const float GroundContactSpeed = 2.0f;
        /// <summary>衝突時の微小な変位を除外する水平速度（m/s）</summary>
        private const float MinimumActualSpeed = 0.05f;
        /// <summary>カメラの最低仰角（度）</summary>
        private const float MinimumCameraElevation = 5.0f;
        /// <summary>カメラの最高仰角（度）</summary>
        private const float MaximumCameraElevation = 65.0f;

        /// <summary>注視点から見たカメラの初期位置</summary>
        private static readonly Vector3 InitialCameraOffset = new(0.0f, 1.5f, 5.5f);
        /// <summary>地上移動ステートのハッシュ</summary>
        private static readonly int LocomotionStateId = Animator.StringToHash("Locomotion");
        /// <summary>ローカル左右の移動方向を表す Animator パラメーター</summary>
        private static readonly int MoveXId = Animator.StringToHash("MoveX");
        /// <summary>ローカル前後の移動方向を表す Animator パラメーター</summary>
        private static readonly int MoveZId = Animator.StringToHash("MoveZ");
        /// <summary>走行サイクルの再生倍率を表す Animator パラメーター</summary>
        private static readonly int StrideRateId = Animator.StringToHash("StrideRate");
        /// <summary>水平移動中かどうかを表す Animator パラメーター</summary>
        private static readonly int IsMovingId = Animator.StringToHash("IsMoving");
        /// <summary>踏み切り時のローカル左右方向を表す Animator パラメーター</summary>
        private static readonly int JumpXId = Animator.StringToHash("JumpX");
        /// <summary>踏み切り時のローカル前後方向を表す Animator パラメーター</summary>
        private static readonly int JumpZId = Animator.StringToHash("JumpZ");
        /// <summary>ジャンプ中の Animator パラメーター</summary>
        private static readonly int IsJumpingId = Animator.StringToHash("IsJumping");
        /// <summary>ジャンプの進行度を表す Animator パラメーター</summary>
        private static readonly int JumpProgressId = Animator.StringToHash("JumpProgress");
        /// <summary>射撃モーションを再生する Animator トリガー</summary>
        private static readonly int FireId = Animator.StringToHash("Fire");

        /// <summary>
        /// 床の高さと向きに足裏を追従させるための状態
        /// </summary>
        private struct FootGrounding {
            /// <summary>足裏の高さの補正量</summary>
            public float HeightOffset { get; set; }
            /// <summary>足裏が床の向きに追従するウェイト</summary>
            public float RotationWeight { get; set; }
            /// <summary>直近の床面の法線</summary>
            public Vector3 GroundNormal { get; set; }
        }

        private readonly RaycastHit[] _footGroundHits = new RaycastHit[8];

        [SerializeField, Tooltip("キャラクターを追従するカメラ")]
        private Camera _followCamera;
        [SerializeField, Min(0.0f), Tooltip("右スティックの水平カメラ速度（度/秒）")]
        private float _cameraYawSpeed = 150.0f;
        [SerializeField, Min(0.0f), Tooltip("右スティックの垂直カメラ速度（度/秒）")]
        private float _cameraPitchSpeed = 90.0f;
        [SerializeField, Min(0.0f), Tooltip("走行速度（m/s）")]
        private float _runSpeed = 4.0f;
        [SerializeField, Min(0.0f), Tooltip("この速度以下の移動入力と減速中の速度を停止として扱う（m/s）")]
        private float _minimumMoveSpeed = 0.5f;
        [SerializeField, Min(0.01f), Tooltip("移動入力中の水平速度の変化量（m/s²）")]
        private float _acceleration = 18.0f;
        [SerializeField, Min(0.01f), Tooltip("移動入力を離したときの減速度（m/s²）")]
        private float _brakingDeceleration = 10.0f;
        [SerializeField, Min(0.0f), Tooltip("旋回速度（度/秒）")]
        private float _turnSpeed = 540.0f;
        [SerializeField, Min(0.0f), Tooltip("ジャンプの高さ（m）")]
        private float _jumpHeight = 1.0f;

        private Animator _animator;
        private CharacterController _characterController;
        private Vector3 _requestedHorizontalVelocity;
        private Vector3 _actualHorizontalVelocity;
        private float _verticalVelocity;
        private float _cameraYaw;
        private float _cameraElevation;
        private float _jumpElapsedTime;
        private bool _isJumping;
        private FootGrounding _leftFootGrounding;
        private FootGrounding _rightFootGrounding;
        private float _pelvisOffset;

        /// <summary>
        /// Animator、CharacterController、カメラの仰角を初期化
        /// </summary>
        private void Awake() {
            _animator = GetComponent<Animator>();
            _animator.applyRootMotion = false;
            _characterController = GetComponent<CharacterController>();
            _cameraElevation = Vector3.Angle(Vector3.forward, InitialCameraOffset);
        }

        /// <summary>
        /// 入力に応じてカメラ角度、移動、ジャンプ、射撃を更新
        /// </summary>
        private void Update() {
            var keyboard = Keyboard.current;
            var gamepad = Gamepad.current;
            var input = ReadMovementInput(keyboard, gamepad);
            var deltaTime = Time.deltaTime;
            var cameraInput = gamepad?.rightStick.ReadValue() ?? Vector2.zero;
            _cameraYaw = Mathf.Repeat(_cameraYaw + (cameraInput.x * _cameraYawSpeed * deltaTime), 360.0f);
            _cameraElevation = Mathf.Clamp(_cameraElevation - (cameraInput.y * _cameraPitchSpeed * deltaTime), MinimumCameraElevation, MaximumCameraElevation);

            var cameraForward = Quaternion.AngleAxis(_cameraYaw, Vector3.up) * Vector3.back;
            var cameraRight = Vector3.Cross(Vector3.up, cameraForward);
            var direction = (cameraRight * input.x) + (cameraForward * input.y);

            var targetVelocity = direction * _runSpeed;
            var minimumSpeedSquared = _minimumMoveSpeed * _minimumMoveSpeed;
            var isBraking = targetVelocity.sqrMagnitude <= minimumSpeedSquared;
            var speedChangeRate = isBraking ? _brakingDeceleration : _acceleration;
            _requestedHorizontalVelocity = Vector3.MoveTowards(_requestedHorizontalVelocity, isBraking ? Vector3.zero : targetVelocity, speedChangeRate * deltaTime);
            if (isBraking && _requestedHorizontalVelocity.sqrMagnitude <= minimumSpeedSquared) {
                _requestedHorizontalVelocity = Vector3.zero;
            }

            if (!isBraking) {
                var targetRotation = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, _turnSpeed * deltaTime);
            }

            var jumpPressed = (keyboard?.spaceKey.wasPressedThisFrame ?? false) || (gamepad?.buttonSouth.wasPressedThisFrame ?? false);
            MoveCharacter(jumpPressed, deltaTime);
            UpdateLocomotionAnimation();

            var firePressed = (gamepad?.rightTrigger.wasPressedThisFrame ?? false) || (Mouse.current?.leftButton.wasPressedThisFrame ?? false);
            if (firePressed) {
                _animator.SetTrigger(FireId);
            }
        }

        /// <summary>
        /// キャラクターの移動後にカメラを追従
        /// </summary>
        private void LateUpdate() {
            var target = transform.position + Vector3.up;
            var cameraOffset = Quaternion.Euler(-_cameraElevation, _cameraYaw, 0.0f) * (Vector3.forward * InitialCameraOffset.magnitude);
            var cameraRotation = Quaternion.LookRotation(-cameraOffset);
            _followCamera.transform.SetPositionAndRotation(target + cameraOffset, cameraRotation);
        }

        /// <summary>
        /// 左右の足裏と腰をそれぞれの床の高さに合わせる
        /// </summary>
        /// <param name="layerIndex">IK パスを実行する Animator レイヤー</param>
        private void OnAnimatorIK(int layerIndex) {
            var state = _animator.GetCurrentAnimatorStateInfo(layerIndex);
            var grounded = _characterController.isGrounded;
            var moving = grounded && state.shortNameHash == LocomotionStateId && _actualHorizontalVelocity != Vector3.zero;
            var smoothing = 1.0f - Mathf.Exp(-Time.deltaTime / GroundingSmoothingTime);
            var leftWeight = moving ? GetFootContactWeight(state.normalizedTime, 0.37f) : 1.0f;
            var rightWeight = moving ? GetFootContactWeight(state.normalizedTime, 0.88f) : 1.0f;
            ApplyFootGrounding(AvatarIKGoal.LeftFoot, grounded, leftWeight, smoothing, ref _leftFootGrounding);
            ApplyFootGrounding(AvatarIKGoal.RightFoot, grounded, rightWeight, smoothing, ref _rightFootGrounding);

            var lowestOffset = Mathf.Min(_leftFootGrounding.HeightOffset, _rightFootGrounding.HeightOffset);
            var targetPelvisOffset = grounded ? Mathf.Clamp(lowestOffset * 0.65f, -MaximumPelvisDrop, 0.0f) : 0.0f;
            _pelvisOffset = Mathf.Lerp(_pelvisOffset, targetPelvisOffset, smoothing);
            _animator.bodyPosition += Vector3.up * _pelvisOffset;
        }

        /// <summary>
        /// 衝突を考慮して移動し、跳躍と接地の状態を更新
        /// </summary>
        /// <param name="jumpPressed">ジャンプ入力が押されたか</param>
        /// <param name="deltaTime">フレームの経過時間</param>
        private void MoveCharacter(bool jumpPressed, float deltaTime) {
            var launchSpeed = Mathf.Sqrt(2.0f * Gravity * _jumpHeight);
            var jumpStarted = jumpPressed && _characterController.isGrounded && launchSpeed > 0.0f;
            if (_characterController.isGrounded) {
                _verticalVelocity = jumpStarted ? launchSpeed : -GroundContactSpeed;
            }

            var verticalDisplacement = (_verticalVelocity - (0.5f * Gravity * deltaTime)) * deltaTime;
            var beforeMove = transform.position;
            var displacement = (_requestedHorizontalVelocity * deltaTime) + (Vector3.up * verticalDisplacement);
            var collisions = _characterController.Move(displacement);
            _verticalVelocity -= Gravity * deltaTime;
            if ((collisions & CollisionFlags.Above) != 0 && _verticalVelocity > 0.0f) {
                _verticalVelocity = 0.0f;
            }

            var actualDisplacement = transform.position - beforeMove;
            actualDisplacement.y = 0.0f;
            _actualHorizontalVelocity = deltaTime > 0.0f ? actualDisplacement / deltaTime : Vector3.zero;
            if (_actualHorizontalVelocity.sqrMagnitude < MinimumActualSpeed * MinimumActualSpeed) {
                _actualHorizontalVelocity = Vector3.zero;
            }

            if (jumpStarted) {
                var localVelocity = transform.InverseTransformDirection(_actualHorizontalVelocity);
                var direction = _actualHorizontalVelocity.magnitude >= MinimumJumpDirectionSpeed
                    ? new Vector2(localVelocity.x, localVelocity.z).normalized
                    : Vector2.up;
                _animator.SetFloat(JumpXId, direction.x);
                _animator.SetFloat(JumpZId, direction.y);
                _jumpElapsedTime = 0.0f;
            }

            _isJumping = (jumpStarted || _isJumping) && !_characterController.isGrounded;
            _jumpElapsedTime = _isJumping ? _jumpElapsedTime + deltaTime : 0.0f;
            _animator.SetBool(IsJumpingId, _isJumping);
            if (_isJumping) {
                var jumpProgress = Mathf.Clamp01(_jumpElapsedTime * Gravity / (2.0f * launchSpeed));
                _animator.SetFloat(JumpProgressId, jumpProgress);
            }
        }

        /// <summary>
        /// 衝突後の水平速度から走行方向と再生速度を更新
        /// </summary>
        private void UpdateLocomotionAnimation() {
            var localVelocity = transform.InverseTransformDirection(_actualHorizontalVelocity);
            var planarVelocity = new Vector2(localVelocity.x, localVelocity.z);
            var directionalSpeed = Mathf.Abs(planarVelocity.x) + Mathf.Abs(planarVelocity.y);
            var isMoving = directionalSpeed > 0.0f;
            if (isMoving) {
                var blendDirection = planarVelocity / directionalSpeed;
                _animator.SetFloat(MoveXId, blendDirection.x);
                _animator.SetFloat(MoveZId, blendDirection.y);
            }

            _animator.SetFloat(StrideRateId, directionalSpeed / ReferenceStrideSpeed);
            _animator.SetBool(IsMovingId, isMoving);
        }

        /// <summary>
        /// 走行サイクルの接地区間をなだらかなウェイトに変換
        /// </summary>
        /// <param name="normalizedTime">走行サイクルの進行度</param>
        /// <param name="contactStart">走行サイクル中の接地開始位置</param>
        private float GetFootContactWeight(float normalizedTime, float contactStart) {
            const float contactDuration = 0.27f;
            const float blendInDuration = 0.075f;
            const float blendOutDuration = 0.12f;

            var phase = Mathf.Repeat(normalizedTime - contactStart, 1.0f);
            var blendIn = Mathf.SmoothStep(0.0f, 1.0f, phase / blendInDuration);
            var blendOut = Mathf.SmoothStep(0.0f, 1.0f, (contactDuration - phase) / blendOutDuration);
            return Mathf.Min(blendIn, blendOut);
        }

        /// <summary>
        /// アニメーションの足運びに床の高さと向きを反映
        /// </summary>
        /// <param name="foot">補正する足</param>
        /// <param name="grounded">キャラクターが床に接地しているか</param>
        /// <param name="contactWeight">走行サイクルに応じた接地ウェイト</param>
        /// <param name="smoothing">床への追従の補間率</param>
        /// <param name="footGrounding">前フレームまでの床への追従状態</param>
        private void ApplyFootGrounding(AvatarIKGoal foot, bool grounded, float contactWeight, float smoothing, ref FootGrounding footGrounding) {
            var animatedPosition = _animator.GetIKPosition(foot);
            var animatedRotation = _animator.GetIKRotation(foot);
            var targetHeightOffset = 0.0f;
            var targetRotationWeight = 0.0f;
            var footBottomHeight = foot == AvatarIKGoal.LeftFoot ? _animator.leftFeetBottomHeight : _animator.rightFeetBottomHeight;
            var solePosition = animatedPosition - (Vector3.up * footBottomHeight);
            if (grounded && TryGetFootGround(solePosition, out var groundHit)) {
                var heightOffset = Mathf.Clamp(groundHit.point.y - solePosition.y, -MaximumFootHeightCorrection, MaximumFootHeightCorrection);
                targetHeightOffset = heightOffset > 0.0f ? heightOffset : heightOffset * contactWeight;
                targetRotationWeight = contactWeight;
                footGrounding.GroundNormal = footGrounding.RotationWeight > 0.0f
                    ? Vector3.Slerp(footGrounding.GroundNormal, groundHit.normal, smoothing)
                    : groundHit.normal;
            }

            footGrounding.HeightOffset = Mathf.Lerp(footGrounding.HeightOffset, targetHeightOffset, smoothing);
            footGrounding.RotationWeight = Mathf.Lerp(footGrounding.RotationWeight, targetRotationWeight, smoothing);

            var adjustPosition = Mathf.Abs(footGrounding.HeightOffset) > 0.001f || Mathf.Abs(_pelvisOffset) > 0.001f;
            _animator.SetIKPositionWeight(foot, adjustPosition ? 1.0f : 0.0f);
            if (adjustPosition) {
                _animator.SetIKPosition(foot, animatedPosition + (Vector3.up * footGrounding.HeightOffset));
            }

            _animator.SetIKRotationWeight(foot, footGrounding.RotationWeight);
            if (footGrounding.RotationWeight > 0.001f) {
                var groundRotation = Quaternion.FromToRotation(animatedRotation * Vector3.up, footGrounding.GroundNormal);
                _animator.SetIKRotation(foot, groundRotation * animatedRotation);
            }
        }

        /// <summary>
        /// 足元にある最も近い上向きの床面を取得
        /// </summary>
        /// <param name="footPosition">補正前の足裏の位置</param>
        /// <param name="groundHit">足を置く床のヒット情報</param>
        private bool TryGetFootGround(Vector3 footPosition, out RaycastHit groundHit) {
            var origin = footPosition + (Vector3.up * FootProbeHeight);
            var hitCount = Physics.RaycastNonAlloc(origin, Vector3.down, _footGroundHits, FootProbeDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var nearestDistance = float.PositiveInfinity;
            groundHit = default;
            for (var i = 0; i < hitCount; i++) {
                var hit = _footGroundHits[i];
                if (hit.collider == _characterController || hit.normal.y < 0.5f || hit.distance >= nearestDistance) {
                    continue;
                }

                groundHit = hit;
                nearestDistance = hit.distance;
            }

            return nearestDistance < float.PositiveInfinity;
        }

        /// <summary>
        /// キーボードとパッドから方向と入力の強さを取得
        /// </summary>
        /// <param name="keyboard">現在のキーボード</param>
        /// <param name="gamepad">現在のゲームパッド</param>
        private Vector2 ReadMovementInput(Keyboard keyboard, Gamepad gamepad) {
            if (keyboard != null) {
                var right = keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed;
                var left = keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed;
                var forward = keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed;
                var back = keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed;
                var keyboardInput = new Vector2((right ? 1 : 0) - (left ? 1 : 0), (forward ? 1 : 0) - (back ? 1 : 0));
                if (keyboardInput != Vector2.zero) {
                    return keyboardInput.normalized;
                }
            }

            if (gamepad == null) {
                return Vector2.zero;
            }

            var stickInput = gamepad.leftStick.ReadValue();
            return stickInput != Vector2.zero ? Vector2.ClampMagnitude(stickInput, 1.0f) : Vector2.ClampMagnitude(gamepad.dpad.ReadValue(), 1.0f);
        }
    }
}