using System;
using GameFramework;
using GameFramework.ActorSystem;
using GameFramework.VfxSystem;
using SampleGame.Battle.Application;
using SampleGame.Core;
using SampleGameEngine;
using UnityEngine;

namespace SampleGame.Battle.Presentation {
    /// <summary>
    /// 敵機の姿勢、装甲の表示、着弾予告を更新する
    /// </summary>
    public sealed class EnemyActorPresenter : ActorPresenter, IEnemyActorViewPort {
        private readonly BattleEnemyActorView _view;
        private readonly EnemyActorViewModel _viewModel;
        private readonly VfxManager _vfxManager;
        private readonly GameObject _warningPrefab;

        private VfxManager.Handle _warningHandle;

        /// <summary>
        /// 表示対象の機体を受け取る
        /// </summary>
        /// <param name="view">機体の表示先</param>
        /// <param name="viewModel">機体の表示状態</param>
        /// <param name="vfxManager">着弾予告の再生先</param>
        /// <param name="warningPrefab">着弾予告のVfx Prefab</param>
        public EnemyActorPresenter(BattleEnemyActorView view, EnemyActorViewModel viewModel, VfxManager vfxManager, GameObject warningPrefab) {
            _view = view;
            _viewModel = viewModel;
            _vfxManager = vfxManager;
            _warningPrefab = warningPrefab;
        }

        /// <inheritdoc/>
        public Transform GetBodyTransform() => _view.Transform;

        /// <inheritdoc/>
        public void Present(IEnemyState enemy, Vector3 target) {
            var position = enemy.Position;
            _view.SetFlightPose(new Vector3(position.X, position.Y, position.Z), target, enemy.Id);
            _viewModel.SetFlash(enemy.IsFlashing);
            if (enemy.WarningRatio <= 0.0f) {
                StopWarning();
                return;
            }

            var point = enemy.Target;
            var impactPosition = new Vector3(point.X, point.Y, point.Z) + Vector3.up * 0.15f;
            UpdateWarning(impactPosition, enemy.BlastRadius, enemy.WarningRatio);
        }

        /// <inheritdoc/>
        protected override void ActivateInternal(IScope scope) => _view.Bind(_viewModel, scope);

        /// <inheritdoc/>
        protected override void DeactivateInternal() => StopWarning();

        /// <summary>
        /// 着弾予告を開始し、再生中は位置と範囲を更新する
        /// </summary>
        /// <param name="position">着弾予告の表示位置</param>
        /// <param name="radius">着弾範囲の半径</param>
        /// <param name="remaining">予告の残り時間の割合</param>
        private void UpdateWarning(Vector3 position, float radius, float remaining) {
            var start = !_warningHandle.IsValid;
            if (start) {
                _warningHandle = _vfxManager.Get(new VfxContext {
                    prefab = _warningPrefab,
                    relativePosition = position,
                    localScale = Vector3.one,
                });
            }

            if (!_warningHandle.TryGetComponent<BattleImpactWarningVfxComponent>(out var warning)) {
                StopWarning();
                throw new InvalidOperationException("The impact warning prefab must contain a BattleImpactWarningVfxComponent.");
            }

            _warningHandle.ContextPosition = position;
            warning.SetWarning(_view.Position - position, radius, remaining);
            if (start) {
                _warningHandle.Play();
            }
        }

        /// <summary>
        /// 着弾予告を停止して再生ハンドルを解放する
        /// </summary>
        private void StopWarning() {
            _warningHandle.Dispose();
            _warningHandle = default;
        }
    }
}
