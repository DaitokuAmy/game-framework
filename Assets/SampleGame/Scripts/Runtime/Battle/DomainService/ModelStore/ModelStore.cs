using System;
using System.Numerics;
using SampleGame.Battle.Domain;
using SampleGame.Core;

namespace SampleGame.Battle.DomainService {
    /// <summary>
    /// Battle セッションで利用するモデルを保持する
    /// </summary>
    internal sealed class ModelStore : IDisposable {
        /// <summary>出撃先として確定したミッションのモデル</summary>
        public MissionModel Mission { get; private set; }
        /// <summary>生成が完了したステージのモデル</summary>
        public StageModel Stage { get; private set; }
        /// <summary>バトルに参加するプレイヤーのモデル</summary>
        public PlayerModel Player { get; private set; }
        /// <summary>防衛戦の進行</summary>
        public DefenseModel Defense { get; private set; }

        /// <inheritdoc/>
        public void Dispose() => ClearBattle();

        /// <summary>
        /// 開始するバトルのミッション、ステージ、プレイヤーのモデルを生成して保持する
        /// </summary>
        /// <param name="mission">確定したミッションのマスター</param>
        /// <param name="stage">生成が完了したステージのマスター</param>
        /// <param name="player">バトルに参加するプレイヤーのマスター</param>
        public void CreateBattle(IBattleMissionMaster mission, IBattleStageMaster stage, IBattlePlayerMaster player) {
            (Mission, Stage, Player) = (new MissionModel(mission), new StageModel(stage), new PlayerModel(player));
        }

        /// <summary>
        /// 読み込み済みの任務に対応する防衛戦を生成する
        /// </summary>
        /// <param name="plan">出撃条件</param>
        /// <param name="relay">防衛地点</param>
        /// <param name="approaches">敵の進入口の座標一覧</param>
        public void CreateDefense(SortiePlan plan, Vector3 relay, Vector3[] approaches) {
            Defense = new DefenseModel(plan, Mission.Master.InitialCount, Mission.Master.SniperInterval, Mission.Master.ApproachHeight, relay, approaches);
        }

        /// <summary>
        /// 保持しているバトルのモデルを解放する
        /// </summary>
        public void ClearBattle() => (Mission, Stage, Player, Defense) = (null, null, null, null);
    }
}
