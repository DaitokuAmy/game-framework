using System;
using GameFramework;
using SampleGame.OutGame.Domain;

namespace SampleGame.OutGame.DomainService {
    /// <summary>
    /// OutGame セッションで利用するモデルを保持する
    /// </summary>
    internal sealed class ModelStore : IDisposable {
        private readonly IdModelStorage<string, MissionModel> _missionModelStorage = new();

        /// <summary>出撃準備のモデル</summary>
        public SortieModel Sortie { get; } = new();

        /// <summary>
        /// 指定した ID のミッションモデルを取得する
        /// </summary>
        /// <param name="id">ミッションの ID</param>
        public MissionModel GetMission(string id) => _missionModelStorage.Get(id);

        /// <summary>
        /// 指定した ID のミッションモデルを生成する
        /// </summary>
        /// <param name="id">ミッションの ID</param>
        public MissionModel CreateMission(string id) => _missionModelStorage.Create<MissionModel>(id);

        /// <summary>
        /// 保持しているミッションモデルを解放する
        /// </summary>
        public void ClearMissions() => _missionModelStorage.Clear();

        /// <inheritdoc/>
        public void Dispose() => _missionModelStorage.Dispose();
    }
}
