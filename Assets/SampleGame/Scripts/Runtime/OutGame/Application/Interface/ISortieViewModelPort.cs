using System.Collections.Generic;
using SampleGame.Core;
using UnityEngine;

namespace SampleGame.OutGame.Application {
    /// <summary>
    /// 出撃準備の表示状態を更新する
    /// </summary>
    public interface ISortieViewModelPort {
        /// <summary>
        /// 装備欄に表示する兵科を指定する
        /// </summary>
        /// <param name="role">選択中の兵科</param>
        void SetRole(SortieRole? role);

        /// <summary>
        /// ミッション一覧と初期フォーカスを設定する
        /// </summary>
        /// <param name="names">表示順のミッション名</param>
        /// <param name="initialIndex">初期フォーカスのインデックス。項目がなければ負数</param>
        void SetMissionList(IReadOnlyList<string> names, int initialIndex);

        /// <summary>
        /// ミッションの詳細とサムネイルを設定する
        /// </summary>
        /// <param name="heading">詳細欄の見出し</param>
        /// <param name="description">作戦説明</param>
        /// <param name="thumbnail">サムネイル。null の場合は共通画像</param>
        /// <param name="isLoading">画像を読み込み中かどうか</param>
        void SetMissionPreview(string heading, string description, Texture2D thumbnail, bool isLoading = false);

        /// <summary>決定した行のインデックスを設定する</summary>
        /// <param name="index">行インデックス。未決定の場合は負数</param>
        void SetSelectedMissionIndex(int index);
    }
}
