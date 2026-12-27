using GameFramework.NavigationSystem;
using UnityEngine;
using VContainer;

namespace SampleGame.Battle.Infrastructure {
    /// <summary>
    /// Battle シーンの設定とサービスを所属 Session に登録する
    /// </summary>
    public sealed class BattleServiceInstaller : ServiceInstaller {
        [SerializeField, Tooltip("Battle の入力を受け取るコンポーネント")]
        private UnityUserInputSource _userInputSource;

        /// <inheritdoc/>
        protected override void Configure(IContainerBuilder builder) => builder.RegisterInstance(_userInputSource);
    }
}
