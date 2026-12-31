using System.Collections;
using GameFramework.ProjectileSystem;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// BulletProjectile の飛翔と衝突を ParticleSystem の再生に接続する
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShurikenBulletProjectileComponent : BulletProjectileComponent {
        [SerializeField, Tooltip("飛翔中に再生するループ")]
        private ParticleSystem _bodyParticleSystem;
        [SerializeField, Tooltip("衝突通知を受けた地点で再生する単発エフェクト")]
        private ParticleSystem _hitParticleSystem;

        /// <inheritdoc/>
        protected override void DisposeInternal() => ClearParticleSystems();

        /// <inheritdoc/>
        protected override void SetSpeedInternal(float speed) {
            SetParticleSpeed(_bodyParticleSystem, speed);
            SetParticleSpeed(_hitParticleSystem, speed);
        }

        /// <inheritdoc/>
        protected override void PlayInternal() {
            ClearParticleSystems();
            if (_bodyParticleSystem != null) {
                _bodyParticleSystem.Play();
            }
        }

        /// <inheritdoc/>
        protected override IEnumerator StopRoutineInternal() {
            if (_bodyParticleSystem != null) {
                _bodyParticleSystem.Stop();
            }

            while ((_bodyParticleSystem != null && _bodyParticleSystem.IsAlive(true)) || (_hitParticleSystem != null && _hitParticleSystem.IsAlive(true))) {
                yield return null;
            }
        }

        /// <inheritdoc/>
        protected override void OnHitCollisionInternal(RaycastHit hit) {
            if (_hitParticleSystem == null) {
                return;
            }

            _hitParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var hitTransform = _hitParticleSystem.transform;
            var rotation = hit.normal.sqrMagnitude > 0.0f ? Quaternion.LookRotation(hit.normal) : hitTransform.rotation;
            hitTransform.SetPositionAndRotation(hit.point, rotation);
            _hitParticleSystem.Play();
        }

        /// <summary>
        /// 飛翔の再利用または廃棄に備えて割り当て済みの再生を解放する
        /// </summary>
        private void ClearParticleSystems() {
            if (_bodyParticleSystem != null) {
                _bodyParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            if (_hitParticleSystem != null) {
                _hitParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        /// <summary>
        /// ルートと子の ParticleSystem に再生速度を設定する
        /// </summary>
        /// <param name="rootParticleSystem">再生階層のルート</param>
        /// <param name="speed">再生速度の倍率</param>
        private static void SetParticleSpeed(ParticleSystem rootParticleSystem, float speed) {
            if (rootParticleSystem == null) {
                return;
            }

            foreach (var particleSystem in rootParticleSystem.GetComponentsInChildren<ParticleSystem>(true)) {
                var main = particleSystem.main;
                main.simulationSpeed = speed;
            }
        }
    }
}
