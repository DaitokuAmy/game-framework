using ActionSequencer;
using GameFramework;
using GameFramework.ActorSystem;
using GameFramework.AttachmentSystem;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// 装備者の手と照準に武器の Body を追従させる
    /// </summary>
    public sealed class BattleWeaponActorView : GameFramework.ActorSystem.ActorView, IAttachment {
        /// <summary>
        /// 武器の表示状態
        /// </summary>
        public interface IViewModel {
            /// <summary>武器を表示するか</summary>
            IReadOnlyObservableProperty<bool> IsBodyActive { get; }
        }

        private readonly BattleWeaponActorData _data;
        private readonly SequencePlayer _sequencePlayer = new();

        private AttachmentComponent _attachmentComponent;
        private SequenceHandle _shotSequenceHandle;
        private Transform _owner;
        private Transform _weaponRoot;
        private Transform _support;
        private Transform _muzzle;
        private Quaternion _reloadRotationOffset;
        private Vector3 _direction;
        private float _reloadRatio;

        /// <summary>発射する弾の生成元</summary>
        public GameObject BulletPrefab => _data.BulletPrefab;
        /// <summary>弾と発光の開始点</summary>
        public Vector3 Muzzle => _muzzle.position;
        /// <summary>発射シーケンスの通知を購読するためのプレイヤー</summary>
        public IReadOnlySequencePlayer SequencePlayer => _sequencePlayer;

        /// <summary>
        /// 武器の表示設定を受け取る
        /// </summary>
        /// <param name="data">武器の表示設定</param>
        public BattleWeaponActorView(BattleWeaponActorData data) {
            _data = data;
        }

        /// <summary>
        /// 武器の有効状態を購読する
        /// </summary>
        /// <param name="viewModel">武器の表示状態</param>
        /// <param name="scope">購読の有効期間</param>
        public void Bind(IViewModel viewModel, IScope scope) {
            viewModel.IsBodyActive.Subscribe(SetBodyActive).RegisterTo(scope);
        }

        /// <summary>
        /// 装備者の右手の武器装着点を追従先にする
        /// </summary>
        /// <param name="owner">装備者のルート</param>
        public void Equip(Transform owner) {
            _owner = owner;
            _direction = owner.forward;
            _reloadRatio = 0.0f;
            var animator = owner.GetComponentInChildren<Animator>(true);
            var humanoid = animator != null && animator.isHuman;
            var rightHand = humanoid ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            _weaponRoot = rightHand != null ? rightHand.Find("WeaponRoot") ?? rightHand : null;
            _support = humanoid ? animator.GetBoneTransform(HumanBodyBones.LeftHand) : null;
            ApplyPose();
        }

        /// <summary>
        /// 発射時に現在の照準から銃口を確定する
        /// </summary>
        /// <param name="direction">照準方向</param>
        /// <param name="reloadRatio">装填残り時間の割合</param>
        public void SetAim(Vector3 direction, float reloadRatio) {
            if (_reloadRatio <= 0.0f && reloadRatio > 0.0f && _weaponRoot != null) {
                _reloadRotationOffset = Quaternion.Inverse(_weaponRoot.rotation) * Transform.rotation;
            }

            _direction = direction;
            _reloadRatio = reloadRatio;
            ApplyPose();
        }

        /// <summary>
        /// 銃口を基準に発射演出を開始する
        /// </summary>
        public void PlayShot() {
            _shotSequenceHandle.Stop();
            _shotSequenceHandle = _sequencePlayer.Play(_data.ShotSequence);
            _sequencePlayer.Update(0.0f);
        }

        /// <inheritdoc/>
        protected override void AttachInternal() {
            _muzzle = Body.Locators["muzzle"];
            _attachmentComponent = Body.GetBodyComponent<AttachmentComponent>();
            _attachmentComponent.RegisterConstraint(this);
        }

        /// <inheritdoc/>
        protected override void DetachInternal() {
            _attachmentComponent.UnregisterAttachment(this);
            _attachmentComponent = null;
            _owner = null;
            _weaponRoot = null;
            _support = null;
            _muzzle = null;
        }

        /// <inheritdoc/>
        protected override void DeactivateInternal() {
            _shotSequenceHandle = default;
            _sequencePlayer.StopAll();
            base.DeactivateInternal();
        }

        /// <inheritdoc/>
        protected override void DisposeInternal() {
            _sequencePlayer.Dispose();
            base.DisposeInternal();
        }

        /// <inheritdoc/>
        protected override void TickInternal(float deltaTime) {
            base.TickInternal(deltaTime);
            _sequencePlayer.Update(deltaTime);
        }

        /// <summary>
        /// 非表示の間に発射演出が残らないようにする
        /// </summary>
        /// <param name="active">表示するか</param>
        private void SetBodyActive(bool active) {
            if (!active) {
                _shotSequenceHandle.Stop();
                _shotSequenceHandle = default;
            }

            Body.SetActive(active);
        }

        /// <summary>
        /// 手の姿勢と照準を合成し、装填中は持ち手に追従する
        /// </summary>
        private void ApplyPose() {
            if (_owner == null) {
                return;
            }

            var forward = Vector3.ProjectOnPlane(_direction, Vector3.up).normalized;
            var grip = _weaponRoot != null ? _weaponRoot.position : _owner.position + Vector3.up * 1.18f;
            var support = _support != null ? _support.position : grip + forward * 0.34f;
            var axis = Vector3.Slerp((support - grip).normalized, _direction, 0.62f);
            var rotation = Quaternion.LookRotation(axis);
            if (_reloadRatio > 0.0f && _weaponRoot != null) {
                var weight = Mathf.SmoothStep(0.0f, 1.0f, Mathf.Min(_reloadRatio, 1.0f - _reloadRatio) * 7.0f);
                rotation = Quaternion.Slerp(rotation, _weaponRoot.rotation * _reloadRotationOffset, weight);
            }

            Transform.SetPositionAndRotation(grip + rotation * _data.GripOffset, rotation);
        }

        /// <inheritdoc/>
        void IAttachment.ManualUpdate() => ApplyPose();
    }
}
