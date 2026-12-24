using System;
using System.Collections.Generic;

namespace SampleGame.OutGame.Domain {
    /// <summary>
    /// 出撃準備のミッション一覧と決定済みのミッションを保持する
    /// </summary>
    public sealed class SortieModel {
        /// <summary>テーブル順の選択可能なミッション</summary>
        public IReadOnlyList<MissionModel> Missions { get; private set; } = Array.Empty<MissionModel>();
        /// <summary>出撃先として決定したミッション</summary>
        public MissionModel SelectedMission { get; private set; }

        /// <summary>
        /// 選択可能なミッション一覧を設定し、出撃先の決定を解除する
        /// </summary>
        /// <param name="missions">テーブル順の選択可能なミッション</param>
        public void SetMissions(IReadOnlyList<MissionModel> missions) {
            Missions = missions;
            ClearMissionSelection();
        }

        /// <summary>
        /// 一覧にあるミッションを出撃先として決定する
        /// </summary>
        /// <param name="missionId">決定したミッションの ID</param>
        public void SelectMission(string missionId) {
            foreach (var mission in Missions) {
                if (mission.Id == missionId) {
                    SelectedMission = mission;
                    return;
                }
            }

            throw new ArgumentException("The mission ID is not in the sortie mission list.", nameof(missionId));
        }

        /// <summary>
        /// ミッションの決定を解除する
        /// </summary>
        public void ClearMissionSelection() => SelectedMission = null;
    }
}
