using System.Collections.Generic;
using GameFramework.VfxSystem;
using UnityAIParticleSystem;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// UnityAIParticleSystem の再生コンポーネントを VfxManager に接続する
    /// </summary>
    public sealed class UnityAIParticleVfxConnector : IVfxComponentCollector {
        /// <summary>
        /// ParticleEffectPlayer を VfxManager の再生操作に対応させる
        /// </summary>
        private sealed class PlayerVfxComponent : IVfxComponent {
            private readonly ParticleEffectPlayer _player;

            /// <inheritdoc/>
            bool IVfxComponent.IsPlaying => _player.IsAlive();

            /// <summary>
            /// 制御する再生コンポーネントを保持する
            /// </summary>
            /// <param name="player">VFX インスタンス内の再生コンポーネント</param>
            public PlayerVfxComponent(ParticleEffectPlayer player) {
                _player = player;
            }

            /// <inheritdoc/>
            void IVfxComponent.Tick(float deltaTime) {
                // 再生時間は ParticleEffectPlayer 自身の Update で進める。
            }

            /// <inheritdoc/>
            void IVfxComponent.Play() => _player.Play();

            /// <inheritdoc/>
            void IVfxComponent.Stop() => _player.Stop();

            /// <inheritdoc/>
            void IVfxComponent.StopImmediate() => _player.Stop(ParticleEffectStopBehavior.StopEmittingAndClear);

            /// <inheritdoc/>
            void IVfxComponent.SetSpeed(float speed) => _player.TimeScale = speed;

            /// <inheritdoc/>
            void IVfxComponent.SetLodLevel(int level) {
            }
        }

        /// <inheritdoc/>
        void IVfxComponentCollector.Collect(GameObject instance, ICollection<IVfxComponent> components) {
            foreach (var player in instance.GetComponentsInChildren<ParticleEffectPlayer>(true)) {
                if (player.enabled) {
                    components.Add(new PlayerVfxComponent(player));
                }
            }
        }
    }
}
