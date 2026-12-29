using UnityEngine;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// 一発の弾の飛行を追跡する。再生終了後も最終位置を参照できる
    /// </summary>
    public interface IProjectileHandle {
        /// <summary>現在のワールド座標</summary>
        Vector3 Position { get; }
        /// <summary>飛行を終了したか</summary>
        bool IsDone { get; }

        /// <summary>
        /// 着弾演出を再生し、着弾位置で飛行を停止する
        /// </summary>
        /// <param name="point">着弾位置</param>
        /// <param name="normal">接触面の外向き法線</param>
        void Hit(Vector3 point, Vector3 normal);
    }
}
