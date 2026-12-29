using System.Collections;
using GameFramework.ProjectileSystem;
using UnityAIParticleSystem;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// BeamProjectile の照射と衝突を AI Particle の再生に接続する
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UnityAIParticleBeamProjectileComponent : BeamProjectileComponent {
        [SerializeField, Tooltip("ビーム直下に置く芯のメッシュ。ローカル Z=-1 から 0 を照射区間として伸縮する")]
        private Transform _shaft;
        [SerializeField, Tooltip("ビーム区間のループ。ビーム直下の独立した Prefab を指定する")]
        private ParticleEffectPlayer _bodyPlayer;
        [SerializeField, Tooltip("照射距離で発生範囲を変える要素キー。元の発生形状はローカル Z 幅を 1 とする")]
        private string _bodyElementKey = "body";
        [SerializeField, Tooltip("ビーム起点の銃口で再生するループ")]
        private ParticleEffectPlayer _muzzlePlayer;
        [SerializeField, Tooltip("ビーム先端で再生するループ")]
        private ParticleEffectPlayer _headPlayer;
        [SerializeField, Tooltip("接触中に先端で再生するループ")]
        private ParticleEffectPlayer _contactPlayer;
        [SerializeField, Tooltip("衝突通知を受けた地点で再生する単発エフェクト")]
        private ParticleEffectPlayer _hitPlayer;

        private bool _contactActive;
        private bool _stopping;

        /// <inheritdoc/>
        protected override void DisposeInternal() => ResetPlayers();

        /// <inheritdoc/>
        protected override void SetSpeedInternal(float speed) {
            if (_bodyPlayer != null) {
                _bodyPlayer.TimeScale = speed;
            }

            if (_muzzlePlayer != null) {
                _muzzlePlayer.TimeScale = speed;
            }

            if (_headPlayer != null) {
                _headPlayer.TimeScale = speed;
            }

            if (_contactPlayer != null) {
                _contactPlayer.TimeScale = speed;
            }

            if (_hitPlayer != null) {
                _hitPlayer.TimeScale = speed;
            }
        }

        /// <inheritdoc/>
        protected override void PlayInternal() {
            ResetPlayers();
            _stopping = false;
            UpdateSpan();
            _bodyPlayer?.Play();
            _muzzlePlayer?.Play();
            _headPlayer?.Play();
            UpdateContact();
        }

        /// <inheritdoc/>
        protected override void TickInternal(float deltaTime) {
            UpdateSpan();
            if (!_stopping) {
                UpdateContact();
            }
        }

        /// <inheritdoc/>
        protected override IEnumerator StopRoutineInternal() {
            _stopping = true;
            _contactActive = false;
            _bodyPlayer?.Stop();
            _muzzlePlayer?.Stop();
            _headPlayer?.Stop();
            _contactPlayer?.Stop();

            while (_bodyPlayer?.IsAlive() == true || _muzzlePlayer?.IsAlive() == true || _headPlayer?.IsAlive() == true ||
                   _contactPlayer?.IsAlive() == true || _hitPlayer?.IsAlive() == true) {
                yield return null;
            }
        }

        /// <inheritdoc/>
        protected override void OnHitCollisionInternal(RaycastHit hit) {
            if (_hitPlayer == null) {
                return;
            }

            _hitPlayer.Stop(ParticleEffectStopBehavior.StopEmittingAndClear);
            var hitTransform = _hitPlayer.transform;
            var rotation = hit.normal.sqrMagnitude > 0.0f ? Quaternion.LookRotation(hit.normal) : hitTransform.rotation;
            hitTransform.SetPositionAndRotation(hit.point, rotation);
            _hitPlayer.Play();
        }

        /// <summary>
        /// 照射区間を伸縮し、両端のエフェクトを移動する
        /// </summary>
        private void UpdateSpan() {
            var headPosition = ProjectileController.HeadPosition;
            var muzzlePosition = ProjectileController.TailPosition;
            var localLength = transform.InverseTransformVector(headPosition - muzzlePosition).magnitude;
            if (_shaft != null) {
                var shaftScale = _shaft.localScale;
                shaftScale.z = localLength;
                _shaft.localScale = shaftScale;
            }

            if (_bodyPlayer != null) {
                _bodyPlayer.TrySetEmissionShapeOverride(
                    _bodyElementKey, new Vector3(1.0f, 1.0f, localLength), new Vector3(0.0f, 0.0f, -localLength * 0.5f));
            }

            if (_muzzlePlayer != null) {
                _muzzlePlayer.transform.position = muzzlePosition;
            }

            if (_headPlayer != null) {
                _headPlayer.transform.position = headPosition;
            }

            if (_contactPlayer != null) {
                _contactPlayer.transform.position = headPosition;
            }
        }

        /// <summary>
        /// 接触状態の変化に合わせて接触ループを開始または停止する
        /// </summary>
        private void UpdateContact() {
            var isHitting = ProjectileController.IsHitting;
            if (_contactPlayer == null || _contactActive == isHitting) {
                return;
            }

            _contactActive = isHitting;
            if (isHitting) {
                _contactPlayer.Stop(ParticleEffectStopBehavior.StopEmittingAndClear);
                _contactPlayer.Play();
            }
            else {
                _contactPlayer.Stop();
            }
        }

        /// <summary>
        /// 照射の再利用または廃棄に備えて割り当て済みの再生を解放する
        /// </summary>
        private void ResetPlayers() {
            _contactActive = false;
            _bodyPlayer?.Stop(ParticleEffectStopBehavior.StopEmittingAndClear);
            _bodyPlayer?.ClearEmissionShapeOverride(_bodyElementKey);
            _muzzlePlayer?.Stop(ParticleEffectStopBehavior.StopEmittingAndClear);
            _headPlayer?.Stop(ParticleEffectStopBehavior.StopEmittingAndClear);
            _contactPlayer?.Stop(ParticleEffectStopBehavior.StopEmittingAndClear);
            _hitPlayer?.Stop(ParticleEffectStopBehavior.StopEmittingAndClear);
        }
    }
}
