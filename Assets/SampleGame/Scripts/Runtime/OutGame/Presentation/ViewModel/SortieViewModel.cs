using System;
using System.Collections.Generic;
using GameFramework;
using SampleGame.Core;
using SampleGame.OutGame.Application;
using SampleGame.OutGame.View;
using UnityEngine;

namespace SampleGame.OutGame.Presentation {
    /// <summary>
    /// 出撃準備画面の表示状態を保持する
    /// </summary>
    public sealed class SortieViewModel : ISortieViewModelPort, ISortieMissionSelectViewModel {
        private readonly ObservableProperty<(IReadOnlyList<string> Names, int InitialIndex)> _missionList =
            new((Array.Empty<string>(), -1));
        private readonly ObservableProperty<SortieRole?> _role = new(null);
        private readonly ObservableProperty<int> _selectedMissionIndex = new(-1);
        private readonly ObservableProperty<(string Heading, string Description, Texture2D Thumbnail, bool IsLoading)> _missionPreview =
            new((string.Empty, string.Empty, null, false));

        private readonly ObservableProperty<bool> _topPortrait = new(false);
        private readonly ObservableProperty<bool> _roleSelectionCovered = new(false);
        private readonly ObservableProperty<bool> _roleInformationCovered = new(false);

        /// <summary>出撃トップの静止画を表示するか</summary>
        public IReadOnlyObservableProperty<bool> TopPortrait => _topPortrait;
        /// <summary>兵科一覧を詳細画面で覆うか</summary>
        public IReadOnlyObservableProperty<bool> RoleSelectionCovered => _roleSelectionCovered;
        /// <summary>兵科情報を武器一覧で覆うか</summary>
        public IReadOnlyObservableProperty<bool> RoleInformationCovered => _roleInformationCovered;
        /// <summary>選択中の兵科</summary>
        public IReadOnlyObservableProperty<SortieRole?> Role => _role;
        /// <inheritdoc/>
        IReadOnlyObservableProperty<(IReadOnlyList<string> Names, int InitialIndex)> ISortieMissionSelectViewModel.MissionList => _missionList;
        /// <inheritdoc/>
        IReadOnlyObservableProperty<(string Heading, string Description, Texture2D Thumbnail, bool IsLoading)> ISortieMissionSelectViewModel.MissionPreview => _missionPreview;

        /// <summary>
        /// 画面に静止画を表示する状態を設定する
        /// </summary>
        /// <param name="visible">表示するか</param>
        public void SetTopPortrait(bool visible) => _topPortrait.Value = visible;

        /// <summary>
        /// 詳細画面を開いたときに兵科一覧を覆う
        /// </summary>
        /// <param name="covered">一覧を隠すか</param>
        public void CoverRoleSelection(bool covered) => _roleSelectionCovered.Value = covered;

        /// <summary>
        /// 武器一覧を開いたときに兵科情報を覆う
        /// </summary>
        /// <param name="covered">兵科情報を隠すか</param>
        public void CoverRoleInformation(bool covered) => _roleInformationCovered.Value = covered;

        /// <inheritdoc/>
        void ISortieViewModelPort.SetRole(SortieRole? role) => _role.Value = role;

        /// <inheritdoc/>
        void ISortieViewModelPort.SetMissionList(IReadOnlyList<string> names, int initialIndex) =>
            _missionList.Value = (names, initialIndex);

        /// <inheritdoc/>
        void ISortieViewModelPort.SetMissionPreview(string heading, string description, Texture2D thumbnail, bool isLoading) =>
            _missionPreview.Value = (heading, description, thumbnail, isLoading);

        /// <inheritdoc/>
        IReadOnlyObservableProperty<int> ISortieMissionSelectViewModel.SelectedMissionIndex => _selectedMissionIndex;

        /// <inheritdoc/>
        void ISortieViewModelPort.SetSelectedMissionIndex(int index) => _selectedMissionIndex.Value = index;
    }
}
