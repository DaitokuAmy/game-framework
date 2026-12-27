using System;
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

        /// <inheritdoc/>
        public void Dispose() => ClearBattle();

        /// <summary>
        /// 開始するバトルのミッションとステージのモデルを生成して保持する
        /// </summary>
        /// <param name="mission">確定したミッションのマスター</param>
        /// <param name="stage">生成が完了したステージのマスター</param>
        public void CreateBattle(IBattleMissionMaster mission, IBattleStageMaster stage) {
            (Mission, Stage) = (new MissionModel(mission), new StageModel(stage));
        }

        /// <summary>
        /// 保持しているバトルのモデルを解放する
        /// </summary>
        public void ClearBattle() => (Mission, Stage) = (null, null);
    }
}
