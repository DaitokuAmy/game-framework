using GameFramework.NavigationSystem;
using SampleGame.OutGame.Application;
using UnityEngine;
using VContainer;

namespace SampleGame.OutGame.Infrastructure {
    /// <summary>
    /// OutGame シーンの設定とサービスを所属 Session に登録する
    /// </summary>
    public sealed class OutGameServiceInstaller : ServiceInstaller {
        [SerializeField, Tooltip("OutGame の入力を受け取るコンポーネント")]
        private UnityUserInputSource _userInputSource;

        /// <inheritdoc/>
        protected override void Configure(IContainerBuilder builder) {
            builder.RegisterInstance<IUserInputSource>(_userInputSource);
        }
    }
}
