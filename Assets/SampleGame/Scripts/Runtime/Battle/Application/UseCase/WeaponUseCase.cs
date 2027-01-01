using SampleGame.Battle.DomainService;
using SampleGame.Core;
using VContainer;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// プレイヤーの射撃、パルス、装填の要求を受け付ける
    /// </summary>
    public sealed class WeaponUseCase {
        [Inject]
        private BattleProgressDomainService _battleProgressDomainService;
        [Inject]
        private BattleDomainService _battleDomainService;

        /// <summary>
        /// 次のロジック更新に対する武器入力を設定する
        /// </summary>
        /// <param name="shoot">射撃要求</param>
        /// <param name="pulse">パルス要求</param>
        /// <param name="reload">手動装填要求</param>
        public void SetFireInput(bool shoot, bool pulse, bool reload) {
            var canOperate = !_battleDomainService.IsPlayerInRestraintAction;
            _battleProgressDomainService.SetWeaponInput(new WeaponInput(canOperate && shoot, canOperate && pulse, canOperate && reload));
        }
    }
}
