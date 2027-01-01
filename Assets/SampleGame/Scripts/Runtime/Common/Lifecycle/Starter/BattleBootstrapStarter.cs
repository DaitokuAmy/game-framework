using GameFramework.BootSystem;
using SampleGame.Battle.Application;
using UnityEngine;

namespace SampleGame.Lifecycle {
    /// <summary>
    /// バトルシーンの直接再生時に出撃条件を指定する
    /// </summary>
    public sealed class BattleBootstrapStarter : BootstrapStarter {
        [SerializeField]
        private string _missionId = "mission_001";
        [SerializeField]
        private string _battleLoadoutId = "0001";
        [SerializeField]
        private string _weaponId = "0001";
        [SerializeField, Range(0, 4)]
        private int _difficulty;

        /// <inheritdoc/>
        protected override int NodeId => AppNavigator.Id.Battle;

        /// <inheritdoc/>
        protected override object[] GetCustomArguments() =>
            new object[] { new BattleDirectPlayDto(_missionId, _battleLoadoutId, _weaponId, _difficulty) };
    }
}
