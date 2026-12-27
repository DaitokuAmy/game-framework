using UnityEngine;
using UnityEngine.UI;

namespace SampleGame.Battle.View {
    /// <summary>
    /// 防衛計器の共通色とゲージの表示方法
    /// </summary>
    internal static class HudStyle {
        public static readonly Color32 Amber = new(255, 189, 81, 255);
        public static readonly Color32 Red = new(255, 92, 81, 255);
        public static readonly Color32 Blue = new(99, 226, 245, 255);

        /// <summary>
        /// 左端を基準にゲージの表示幅を変える
        /// </summary>
        /// <param name="fill">左端にピボットを置いたゲージ</param>
        /// <param name="ratio">表示割合</param>
        public static void SetFill(Image fill, float ratio) {
            fill.rectTransform.localScale = new Vector3(Mathf.Clamp01(ratio), 1.0f, 1.0f);
        }
    }
}
