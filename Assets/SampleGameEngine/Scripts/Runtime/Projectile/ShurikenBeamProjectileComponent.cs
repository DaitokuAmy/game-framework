using System.Collections;
using GameFramework.ProjectileSystem;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// BeamProjectile の照射と衝突を ParticleSystem の再生に接続する
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShurikenBeamProjectileComponent : BeamProjectileComponent {
        [SerializeField, Tooltip("ビーム直下に置く芯のメッシュ。ローカル Z=-1 から 0 を照射区間として伸縮する")]
        private Transform _shaft;
        [SerializeField, Tooltip("ビーム区間のループ。ビーム直下の独立した Prefab を指定する")]
        private ParticleSystem _bodyParticleSystem;
        [SerializeField, Tooltip("ビーム起点の銃口で再生するループ")]
        private ParticleSystem _muzzleParticleSystem;
        [SerializeField, Tooltip("ビーム先端で再生するループ")]
        private ParticleSystem _headParticleSystem;
        [SerializeField, Tooltip("接触中に先端で再生するループ")]
        private ParticleSystem _contactParticleSystem;
        [SerializeField, Tooltip("衝突通知を受けた地点で再生する単発エフェクト")]
        private ParticleSystem _hitParticleSystem;

        private bool _contactActive;
        private bool _stopping;

        /// <inheritdoc/>
        protected override void DisposeInternal() => ClearParticleSystems();

        /// <inheritdoc/>
        protected override void SetSpeedInternal(float speed) {
            SetParticleSpeed(_bodyParticleSystem, speed);
            SetParticleSpeed(_muzzleParticleSystem, speed);
            SetParticleSpeed(_headParticleSystem, speed);
            SetParticleSpeed(_contactParticleSystem, speed);
            SetParticleSpeed(_hitParticleSystem, speed);
        }

        /// <inheritdoc/>
        protected override void PlayInternal() {
            ClearParticleSystems();
            _stopping = false;
            UpdateSpan();
            if (_bodyParticleSystem != null) {
                _bodyParticleSystem.Play();
            }
            if (_muzzleParticleSystem != null) {
                _muzzleParticleSystem.Play();
            }
            if (_headParticleSystem != null) {
                _headParticleSystem.Play();
            }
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
            if (_bodyParticleSystem != null) {
                _bodyParticleSystem.Stop();
            }
            if (_muzzleParticleSystem != null) {
                _muzzleParticleSystem.Stop();
            }
            if (_headParticleSystem != null) {
                _headParticleSystem.Stop();
            }
            if (_contactParticleSystem != null) {
                _contactParticleSystem.Stop();
            }

            while ((_bodyParticleSystem != null && _bodyParticleSystem.IsAlive(true)) || (_muzzleParticleSystem != null && _muzzleParticleSystem.IsAlive(true)) || (_headParticleSystem != null && _headParticleSystem.IsAlive(true)) ||
                   (_contactParticleSystem != null && _contactParticleSystem.IsAlive(true)) || (_hitParticleSystem != null && _hitParticleSystem.IsAlive(true))) {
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

            if (_bodyParticleSystem != null) {
                var shape = _bodyParticleSystem.shape;
                var scale = shape.scale;
                scale.z = localLength;
                shape.scale = scale;

                var center = shape.position;
                center.z = -localLength * 0.5f;
                shape.position = center;
            }

            if (_muzzleParticleSystem != null) {
                _muzzleParticleSystem.transform.position = muzzlePosition;
            }

            if (_headParticleSystem != null) {
                _headParticleSystem.transform.position = headPosition;
            }

            if (_contactParticleSystem != null) {
                _contactParticleSystem.transform.position = headPosition;
            }
        }

        /// <summary>
        /// 接触状態の変化に合わせて接触ループを開始または停止する
        /// </summary>
        private void UpdateContact() {
            var isHitting = ProjectileController.IsHitting;
            if (_contactParticleSystem == null || _contactActive == isHitting) {
                return;
            }

            _contactActive = isHitting;
            _contactParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (isHitting) {
                _contactParticleSystem.Play();
            }
        }

        /// <summary>
        /// 照射の再利用または廃棄に備えて割り当て済みの再生を解放する
        /// </summary>
        private void ClearParticleSystems() {
            _contactActive = false;
            if (_bodyParticleSystem != null) {
                _bodyParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            if (_muzzleParticleSystem != null) {
                _muzzleParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            if (_headParticleSystem != null) {
                _headParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            if (_contactParticleSystem != null) {
                _contactParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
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
