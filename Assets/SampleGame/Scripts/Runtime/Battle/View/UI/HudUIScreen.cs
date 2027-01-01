using GameFramework;
using GameFramework.UISystem;
using UnityEngine;

namespace SampleGame.Battle.View {
    /// <summary>
    /// 防衛戦の計器を接続し、戦闘から戦果画面へ切り替える
    /// </summary>
    public sealed class HudUIScreen : UIScreen {
        [SerializeField]
        private GameObject _instruments;
        [SerializeField]
        private MissionUIView _missionView;
        [SerializeField]
        private HealthUIView _healthView;
        [SerializeField]
        private WeaponStatusUIView _weaponView;
        [SerializeField]
        private RadarUIView _radarView;
        [SerializeField]
        private ResultUIView _resultView;

        /// <summary>
        /// 画面の有効期間に各計器と戦果の表示を接続する
        /// </summary>
        /// <param name="viewModel">防衛戦の表示値</param>
        /// <param name="scope">画面の有効期間</param>
        public void Bind(IHudViewModel viewModel, IScope scope) {
            _missionView.Bind(viewModel, scope);
            _healthView.Bind(viewModel, scope);
            _weaponView.Bind(viewModel, scope);
            _radarView.Bind(viewModel, scope);
            _resultView.Bind(viewModel, scope);
            viewModel.Result.Subscribe(result => {
                _instruments.SetActive(!result.HasValue);
                _resultView.gameObject.SetActive(result.HasValue);
            }).RegisterTo(scope);
        }
    }
}
