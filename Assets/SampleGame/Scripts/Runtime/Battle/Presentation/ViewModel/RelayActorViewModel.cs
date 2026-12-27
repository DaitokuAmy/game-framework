using GameFramework;
using GameFramework.ActorSystem;
using SampleGameEngine;

namespace SampleGame.Battle.Presentation {
    /// <summary>
    /// 中継機の耐久と破壊演出の表示状態を保持する
    /// </summary>
    public sealed class RelayActorViewModel : ActorViewModel, BattleRelayActorView.IViewModel {
        private readonly ObservableProperty<int> _integrity = new(100);
        private readonly ObservableProperty<float?> _wreckProgress = new(null);

        /// <inheritdoc/>
        public IReadOnlyObservableProperty<int> Integrity => _integrity;
        /// <inheritdoc/>
        public IReadOnlyObservableProperty<float?> WreckProgress => _wreckProgress;

        /// <summary>
        /// 中継機の耐久表示を更新する
        /// </summary>
        /// <param name="integrity">中継機の残り耐久率</param>
        public void SetIntegrity(int integrity) => _integrity.Value = integrity;

        /// <summary>
        /// 中継機の破壊演出を進める
        /// </summary>
        /// <param name="progress">破壊演出の進行率</param>
        public void SetWreckProgress(float progress) => _wreckProgress.Value = progress;
    }
}
