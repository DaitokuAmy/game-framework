using GameFramework.NavigationSystem;
using SampleGameEngine;
using UnityEngine;
using VContainer;

namespace SampleGame.Battle.Infrastructure {
    /// <summary>
    /// Battle シーンの設定とサービスを所属 Session に登録する
    /// </summary>
    public sealed class BattleServiceInstaller : ServiceInstaller {
        [SerializeField, Tooltip("Battle の入力を受け取るコンポーネント")]
        private UnityUserInputSource _userInputSource;
        [SerializeField, Tooltip("防衛地点の中継機")]
        private BattleRelayDisplayGimmick _relayPrefab;

        /// <inheritdoc/>
        protected override void Configure(IContainerBuilder builder) {
            builder.RegisterInstance(_userInputSource);
            builder.RegisterInstance(_relayPrefab);
        }
    }
}
