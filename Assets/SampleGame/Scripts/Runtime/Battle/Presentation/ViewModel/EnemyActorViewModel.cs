using GameFramework;
using GameFramework.ActorSystem;
using SampleGameEngine;

namespace SampleGame.Battle.Presentation {
    /// <summary>
    /// 機体の表示種別と被弾状態
    /// </summary>
    public sealed class EnemyActorViewModel : ActorViewModel, BattleEnemyActorView.IViewModel {
        private readonly ObservableProperty<bool> _isFlashing = new(false);

        /// <summary>機種別の Prefab キー</summary>
        public string AssetKey { get; }
        /// <inheritdoc/>
        public IReadOnlyObservableProperty<bool> IsFlashing => _isFlashing;

        /// <summary>
        /// 機種を指定して表示状態を作る
        /// </summary>
        /// <param name="assetKey">機種別の Prefab キー</param>
        public EnemyActorViewModel(string assetKey) => AssetKey = assetKey;

        /// <summary>
        /// 被弾の表示を切り替える
        /// </summary>
        /// <param name="flash">被弾中か</param>
        public void SetFlash(bool flash) => _isFlashing.Value = flash;
    }
}
