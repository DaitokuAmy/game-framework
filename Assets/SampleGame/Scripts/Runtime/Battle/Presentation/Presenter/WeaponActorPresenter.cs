using ActionSequencer;
using GameFramework;
using GameFramework.ActorSystem;
using GameFramework.VfxSystem;
using SampleGame.Battle.Application;
using SampleGame.Presentation;
using SampleGameEngine;
using UnityEngine;

namespace SampleGame.Battle.Presentation {
    /// <summary>
    /// 武器 Actor の表示と装備者への追従を制御する
    /// </summary>
    public sealed class WeaponActorPresenter : ActorPresenter, IWeaponActorViewPort {
        private readonly BattleWeaponActorView _view;
        private readonly BattleWeaponActorView.IViewModel _viewModel;
        private readonly AudioManager _audioManager;
        private readonly VfxManager _vfxManager;
        private bool _beaming;

        /// <inheritdoc/>
        public GameObject BulletPrefab => _view.BulletPrefab;
        /// <inheritdoc/>
        public Vector3 Muzzle => _view.Muzzle;

        /// <summary>
        /// 武器と発射演出の表示先を受け取る
        /// </summary>
        /// <param name="view">武器の表示先</param>
        /// <param name="viewModel">武器の表示状態</param>
        /// <param name="audioManager">武器の効果音</param>
        /// <param name="vfxManager">発射エフェクトの再生先</param>
        public WeaponActorPresenter(BattleWeaponActorView view, BattleWeaponActorView.IViewModel viewModel, AudioManager audioManager, VfxManager vfxManager) {
            _view = view;
            _viewModel = viewModel;
            _audioManager = audioManager;
            _vfxManager = vfxManager;
        }

        /// <inheritdoc/>
        public void Equip(Transform owner) => _view.Equip(owner);

        /// <inheritdoc/>
        public void SetAim(Vector3 direction, float reloadRatio) => _view.SetAim(direction, reloadRatio);

        /// <inheritdoc/>
        public Vector3 Fire() {
            _view.PlayShot();
            return _view.Muzzle;
        }

        /// <inheritdoc/>
        public void SetBeamActive(bool active) {
            if (_beaming == active) {
                return;
            }

            _beaming = active;
            if (active) {
                _view.PlayBeamStart();
            }
            else {
                _view.PlayBeamEnd();
            }
        }

        /// <inheritdoc/>
        protected override void ActivateInternal(IScope scope) {
            _view.Bind(_viewModel, scope);
            _view.SequencePlayer
                .BindSE(_audioManager, scope)
                .BindBodyEffect(_view.Body, _vfxManager, scope);
            var gimmicks = _view.Body.GetBodyComponent<GimmickComponent>();
            _view.SequencePlayer.BindSignalEventHandler<BodyStateGimmickSingleEvent, BodyStateGimmickSingleEventHandler>(
                handler => handler.Setup(gimmicks)).RegisterTo(scope);
        }

        /// <inheritdoc/>
        protected override void DeactivateInternal() {
            _beaming = false;
        }
    }
}
