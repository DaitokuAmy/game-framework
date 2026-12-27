using System.Numerics;
using SampleGame.Core;

namespace SampleGame.Battle.DomainService {
    /// <summary>
    /// 出撃から決着までの防衛戦を操作する
    /// </summary>
    public sealed class DefenseDomainService {
        private readonly ModelStore _modelStore;

        /// <summary>最新の防衛状況</summary>
        public IDefenseState State => _modelStore.Defense;

        /// <summary>
        /// セッションと同じ寿命のモデルストアを受け取る
        /// </summary>
        /// <param name="modelStore">バトルのモデルストア</param>
        internal DefenseDomainService(ModelStore modelStore) => _modelStore = modelStore;

        /// <summary>
        /// 選択した任務と装備で防衛戦を開始する
        /// </summary>
        /// <param name="plan">出撃条件</param>
        /// <param name="relay">防衛地点</param>
        /// <param name="approaches">敵の進入口の座標一覧</param>
        public void Start(SortiePlan plan, Vector3 relay, Vector3[] approaches) => _modelStore.CreateDefense(plan, relay, approaches);

        /// <summary>
        /// 観測した位置と射撃要求を防衛戦に反映する
        /// </summary>
        /// <param name="seconds">経過秒数</param>
        /// <param name="input">位置、照準、武器入力</param>
        public void Tick(float seconds, in DefenseInput input) =>
            _modelStore.Defense.Tick(seconds, input);
    }
}
