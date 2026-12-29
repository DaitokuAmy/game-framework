using System.Collections;
using GameFramework.ProjectileSystem;
using UnityAIParticleSystem;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// BulletProjectile の飛翔と衝突を AI Particle の再生に接続する
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UnityAIParticleBulletProjectileComponent : BulletProjectileComponent {
        [SerializeField, Tooltip("飛翔中に再生するループ")]
        private ParticleEffectPlayer _bodyPlayer;
        [SerializeField, Tooltip("衝突通知を受けた地点で再生する単発エフェクト")]
        private ParticleEffectPlayer _hitPlayer;

        /// <inheritdoc/>
        protected override void DisposeInternal() => ResetPlayers();

        /// <inheritdoc/>
        protected override void SetSpeedInternal(float speed) {
            if (_bodyPlayer != null) {
                _bodyPlayer.TimeScale = speed;
            }

            if (_hitPlayer != null) {
                _hitPlayer.TimeScale = speed;
            }
        }

        /// <inheritdoc/>
        protected override void PlayInternal() {
            ResetPlayers();
            _bodyPlayer?.Play();
        }

        /// <inheritdoc/>
        protected override IEnumerator StopRoutineInternal() {
            _bodyPlayer?.Stop();

            while (_bodyPlayer?.IsAlive() == true || _hitPlayer?.IsAlive() == true) {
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
        /// 飛翔の再利用または廃棄に備えて割り当て済みの再生を解放する
        /// </summary>
        private void ResetPlayers() {
            _bodyPlayer?.Stop(ParticleEffectStopBehavior.StopEmittingAndClear);
            _hitPlayer?.Stop(ParticleEffectStopBehavior.StopEmittingAndClear);
        }
    }
}
