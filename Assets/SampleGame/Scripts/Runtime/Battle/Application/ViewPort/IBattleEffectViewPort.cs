using UnityEngine;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// 戦場の爆発と戦闘曲を制御する
    /// </summary>
    public interface IBattleEffectViewPort {
        /// <summary>
        /// 描画と音声で使用する共通設定を適用
        /// </summary>
        /// <param name="config">バトルの共通設定</param>
        void Prepare(IBattleConfig config);

        /// <summary>
        /// 戦闘曲を開始する
        /// </summary>
        void StartMusic();

        /// <summary>
        /// 戦果に合わせて戦闘曲を終了する
        /// </summary>
        /// <param name="won">防衛に成功したか</param>
        void EndMusic(bool won);

        /// <summary>
        /// 爆発を再生する
        /// </summary>
        /// <param name="point">爆心</param>
        void Explode(Vector3 point);

        /// <summary>
        /// パルスを再生する
        /// </summary>
        /// <param name="point">発動位置</param>
        /// <param name="radius">効果半径</param>
        void Pulse(Vector3 point, float radius);

        /// <summary>
        /// 残っている効果を解除する
        /// </summary>
        void Clear();
    }
}
