using SampleGame.Core;

namespace SampleGame.Battle.DomainService {
    /// <summary>
    /// バトルのモデルを初期化し、現在のバトルを管理する
    /// </summary>
    public sealed class BattleDomainService {
        private readonly ModelStore _modelStore;

        /// <summary>バトルに参加中のプレイヤー ID。バトルが未初期化ならnull</summary>
        public string PlayerId => _modelStore.Player?.Master.Id;

        /// <summary>
        /// Battle セッションのモデルストアを受け取る
        /// </summary>
        /// <param name="modelStore">バトルのモデルを保持するストア</param>
        internal BattleDomainService(ModelStore modelStore) {
            _modelStore = modelStore;
        }

        /// <summary>
        /// 確定したミッション、ステージ、プレイヤーからバトルのモデルを初期化する
        /// </summary>
        /// <param name="mission">出撃先として確定したミッション</param>
        /// <param name="stage">生成が完了したステージ</param>
        /// <param name="player">バトルに参加するプレイヤーのマスター</param>
        public void InitializeBattle(IBattleMissionMaster mission, IBattleStageMaster stage, IBattlePlayerMaster player) {
            _modelStore.CreateBattle(mission, stage, player);
        }

        /// <summary>
        /// 新しい読み込みを始める前に現在のバトルを解除する
        /// </summary>
        public void ClearBattle() => _modelStore.ClearBattle();
    }
}
