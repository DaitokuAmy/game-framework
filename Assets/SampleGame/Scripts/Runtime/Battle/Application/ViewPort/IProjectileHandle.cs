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
        /// 着弾位置で再生を停止する
        /// </summary>
        /// <param name="point">着弾位置</param>
        void Stop(Vector3 point);
    }
}
