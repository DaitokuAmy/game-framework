using UnityEngine;

namespace SampleGame.Test {
    /// <summary>
    /// 検証シーンの待機ポーズで上腕を外側に開くコンポーネント
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Animator))]
    public sealed class TestCharacterIdleArmPose : MonoBehaviour {
        /// <summary>待機ステートのハッシュ</summary>
        private static readonly int IdleStateId = Animator.StringToHash("anim_mot_hum001_idle_lp");

        [SerializeField, Range(0.0f, 30.0f), Tooltip("待機中に左右の上腕を外側へ開く角度")]
        private float _armSpreadAngle = 14.0f;

        private Animator _animator;
        private Transform _leftUpperArm;
        private Transform _rightUpperArm;

        /// <summary>
        /// Humanoid の左右の上腕を取得
        /// </summary>
        private void Awake() {
            _animator = GetComponent<Animator>();
            _leftUpperArm = _animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            _rightUpperArm = _animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        }

        /// <summary>
        /// Animator が評価したポーズに待機ステートの比率に応じた補正を適用
        /// </summary>
        private void LateUpdate() {
            var idleWeight = _animator.GetCurrentAnimatorStateInfo(0).shortNameHash == IdleStateId ? 1.0f : 0.0f;
            if (_animator.IsInTransition(0)) {
                var nextIdleWeight = _animator.GetNextAnimatorStateInfo(0).shortNameHash == IdleStateId ? 1.0f : 0.0f;
                idleWeight = Mathf.Lerp(idleWeight, nextIdleWeight, _animator.GetAnimatorTransitionInfo(0).normalizedTime);
            }

            var angle = _armSpreadAngle * idleWeight;
            if (angle <= 0.0f) {
                return;
            }

            var forward = transform.forward;
            _leftUpperArm.rotation = Quaternion.AngleAxis(-angle, forward) * _leftUpperArm.rotation;
            _rightUpperArm.rotation = Quaternion.AngleAxis(angle, forward) * _rightUpperArm.rotation;
        }
    }
}