using System.Collections.Generic;
using GameFramework;
using UnityEngine;

namespace SampleGame.OutGame.View {
    /// <summary>
    /// ミッション選択画面が購読する表示状態
    /// </summary>
    public interface ISortieMissionSelectViewModel {
        /// <summary>ミッション一覧と初期フォーカス</summary>
        IReadOnlyObservableProperty<(IReadOnlyList<string> Names, int InitialIndex)> MissionList { get; }
        /// <summary>決定したミッションの行インデックス</summary>
        IReadOnlyObservableProperty<int> SelectedMissionIndex { get; }
        /// <summary>ミッションの詳細とサムネイルの読み込み状態</summary>
        IReadOnlyObservableProperty<(string Heading, string Description, Texture2D Thumbnail, bool IsLoading)> MissionPreview { get; }
    }
}
