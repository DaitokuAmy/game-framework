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
        private readonly ObservableProperty<SortieRole> _role = new(SortieRole.Ranger);
        private readonly ObservableProperty<int> _selectedMissionIndex = new(-1);
        private readonly ObservableProperty<(string Heading, string Description, Texture2D Thumbnail, bool IsLoading)> _missionPreview =
            new((string.Empty, string.Empty, null, false));

        /// <summary>選択中の兵科</summary>
        public IReadOnlyObservableProperty<SortieRole> Role => _role;
        /// <inheritdoc/>
        IReadOnlyObservableProperty<(IReadOnlyList<string> Names, int InitialIndex)> ISortieMissionSelectViewModel.MissionList => _missionList;
        /// <inheritdoc/>
        IReadOnlyObservableProperty<(string Heading, string Description, Texture2D Thumbnail, bool IsLoading)> ISortieMissionSelectViewModel.MissionPreview => _missionPreview;

        /// <inheritdoc/>
        void ISortieViewModelPort.SetRole(SortieRole role) => _role.Value = role;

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
