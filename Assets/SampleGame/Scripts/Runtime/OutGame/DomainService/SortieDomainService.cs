using System.Collections.Generic;
using System.Linq;
using SampleGame.Core;
using SampleGame.OutGame.Domain;

namespace SampleGame.OutGame.DomainService {
    /// <summary>
    /// 出撃準備のミッションモデルと選択状態を更新する
    /// </summary>
    public sealed class SortieDomainService {
        private readonly ModelStore _modelStore;

        /// <summary>出撃先として決定したミッションの ID</summary>
        public string SelectedMissionId => _modelStore.Sortie.SelectedMission?.Id;
        /// <summary>兵科情報を閲覧している候補</summary>
        public SortieRole? Candidate { get; private set; }

        /// <summary>
        /// OutGame のモデルストアを受け取る
        /// </summary>
        /// <param name="modelStore">出撃準備のモデルを保持するストア</param>
        internal SortieDomainService(ModelStore modelStore) {
            _modelStore = modelStore;
        }

        /// <summary>
        /// 閲覧候補を記録する
        /// </summary>
        /// <param name="role">閲覧する兵科</param>
        public void SelectRole(SortieRole role) => Candidate = role;

        /// <summary>
        /// 閲覧を終了する
        /// </summary>
        public void ClearRole() => Candidate = null;

        /// <summary>
        /// マスターから出撃準備で選択できるミッションを用意する
        /// </summary>
        /// <param name="masters">テーブル順のミッションマスター</param>
        public void InitializeMissions(IReadOnlyList<IBattleMissionMaster> masters) {
            _modelStore.ClearMissions();
            var missions = new List<MissionModel>(masters.Count);

            foreach (var master in masters) {
                if (master == null || string.IsNullOrWhiteSpace(master.Id) || string.IsNullOrWhiteSpace(master.Name)) {
                    continue;
                }

                if (_modelStore.GetMission(master.Id) == null) {
                    var mission = _modelStore.CreateMission(master.Id);
                    mission.Setup(master);
                    missions.Add(mission);
                }
            }

            _modelStore.Sortie.SetMissions(missions.AsReadOnly());
        }

        /// <summary>
        /// 選択可能なミッションのマスターをテーブル順に取得する
        /// </summary>
        public IReadOnlyList<IBattleMissionMaster> GetMissionMasters() =>
            _modelStore.Sortie.Missions.Select(mission => mission.Master).ToArray();

        /// <summary>
        /// ミッション一覧の指定位置に対応するマスターを取得する
        /// </summary>
        /// <param name="index">ミッション一覧でのインデックス</param>
        public IBattleMissionMaster GetMissionMasterAt(int index) {
            return _modelStore.Sortie.Missions[index].Master;
        }

        /// <summary>
        /// ミッションを出撃先として決定する
        /// </summary>
        /// <param name="missionId">決定したミッションの ID</param>
        public void SelectMission(string missionId) => _modelStore.Sortie.SelectMission(missionId);

        /// <summary>
        /// 出撃先の決定を解除する
        /// </summary>
        public void ClearMissionSelection() => _modelStore.Sortie.ClearMissionSelection();
    }
}
