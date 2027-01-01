using GameFramework.ActorSystem;
using GameFramework.PlayableSystem;
using UnityEngine;
using UnityEngine.Playables;

namespace SampleGame.OutGame.View {
    /// <summary>
    /// 出撃画面でキャラクターの待機モーションと武器の装着を行う
    /// </summary>
    public sealed class SortieCharacterActorView : MonoBehaviour {
        private IActorBodyComponent _motionComponent;
        private Transform _weaponRoot;
        private Transform _support;
        private Transform _weapon;
        private Vector3 _gripOffset;
        private Quaternion _facing;

        /// <summary>
        /// 戦闘用コライダーを無効にし、待機モーションと装備を設定する
        /// </summary>
        /// <param name="controller">待機モーションを持つコントローラー</param>
        /// <param name="weaponPrefab">持たせる武器の Prefab</param>
        /// <param name="gripOffset">武器装着点からの武器固有の位置補正</param>
        /// <param name="layer">撮影専用レイヤー</param>
        public void Attach(RuntimeAnimatorController controller, GameObject weaponPrefab, Vector3 gripOffset, int layer) {
            _facing = transform.localRotation;
            var motion = GetComponent<MotionComponent>();
            _motionComponent = motion;
            var animator = motion.Animator;
            if (animator != null) {
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                motion.SetUpdateMode(DirectorUpdateMode.UnscaledGameTime);
                motion.CreateExtensionLayer().Change(controller, 0.0f);
                if (animator.isHuman) {
                    var rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                    _weaponRoot = rightHand != null ? rightHand.Find("WeaponRoot") ?? rightHand : null;
                    _support = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                }
            }
            if (weaponPrefab != null) {
                _weapon = Instantiate(weaponPrefab, transform).transform;
                _gripOffset = gripOffset;
                UpdateWeaponPose();
            }

            foreach (var collider in GetComponentsInChildren<Collider>(true)) {
                collider.enabled = false;
            }
            foreach (var body in GetComponentsInChildren<Rigidbody>(true)) {
                body.isKinematic = true;
            }
            foreach (var child in GetComponentsInChildren<Transform>(true)) {
                child.gameObject.layer = layer;
            }
        }

        /// <summary>
        /// 出撃画面の構図に合わせた向きに切り替える
        /// </summary>
        /// <param name="weaponCloseup">武器を横から見せる構図か</param>
        public void SetFacing(bool weaponCloseup) => _facing = Quaternion.Euler(0, weaponCloseup ? 62 : 18, 0);

        /// <summary>
        /// プレビューでは戦闘用の移動処理を止めたままモーションだけを更新する
        /// </summary>
        private void Update() {
            _motionComponent?.Tick(Time.unscaledDeltaTime);
        }

        /// <summary>
        /// 待機モーションの手の位置が決まった後で武器を合わせる
        /// </summary>
        private void LateUpdate() {
            transform.localRotation = Quaternion.RotateTowards(transform.localRotation, _facing, 240 * Time.unscaledDeltaTime);
            if (_weapon != null) {
                UpdateWeaponPose();
            }
        }

        /// <summary>
        /// 武器装着点と左手の位置からプレビューの銃口の向きを決める
        /// </summary>
        private void UpdateWeaponPose() {
            var forward = transform.forward;
            var grip = _weaponRoot != null ? _weaponRoot.position : transform.position + Vector3.up * 1.18f;
            var direction = _support != null ? (_support.position - grip).normalized : forward;
            var rotation = Quaternion.LookRotation(Vector3.Slerp(direction, forward, 0.62f));
            _weapon.SetPositionAndRotation(grip + rotation * _gripOffset, rotation);
        }
    }
}
