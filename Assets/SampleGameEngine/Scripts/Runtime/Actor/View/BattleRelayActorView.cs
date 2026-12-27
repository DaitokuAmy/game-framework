using GameFramework;
using GameFramework.ActorSystem;

namespace SampleGameEngine {
    /// <summary>
    /// 中継機の表示状態をPrefabのギミックにつなぐ
    /// </summary>
    public sealed class BattleRelayActorView : GameFramework.ActorSystem.ActorView {
        /// <summary>
        /// 中継機の表示に必要な状態
        /// </summary>
        public interface IViewModel {
            /// <summary>中継機の残り耐久率</summary>
            IReadOnlyObservableProperty<int> Integrity { get; }
            /// <summary>破壊演出の進行率。通常表示の場合はnull</summary>
            IReadOnlyObservableProperty<float?> WreckProgress { get; }
        }

        private const string DisplayGimmickKey = "relay_display";

        /// <summary>
        /// 中継機の表示状態を購読する
        /// </summary>
        /// <param name="viewModel">中継機の表示状態</param>
        /// <param name="scope">購読の有効期間</param>
        public void Bind(IViewModel viewModel, IScope scope) {
            var gimmickComponent = Body.GetBodyComponent<GimmickComponent>();
            foreach (var gimmick in gimmickComponent.GetGimmicks<BattleRelayDisplayGimmick>(DisplayGimmickKey)) {
                viewModel.Integrity.Subscribe(gimmick.SetIntegrity).RegisterTo(scope);
                viewModel.WreckProgress.Subscribe(gimmick.SetWreckProgress).RegisterTo(scope);
            }
        }
    }
}
