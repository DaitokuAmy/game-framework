using UnityEngine;

namespace GameFramework.CollisionSystem {
    /// <summary>
    /// キャストで検出した表面の情報
    /// </summary>
    public readonly struct SurfaceHit {
        /// <summary>ワールド座標での接触点</summary>
        public Vector3 Point { get; }
        /// <summary>ワールド座標での接触面の法線</summary>
        public Vector3 Normal { get; }
        /// <summary>キャストの開始位置から接触までの移動距離</summary>
        public float Distance { get; }

        /// <summary>
        /// 表面の検出情報を生成する
        /// </summary>
        /// <param name="point">ワールド座標での接触点</param>
        /// <param name="normal">ワールド座標での接触面の法線</param>
        /// <param name="distance">キャスト開始から接触までの移動距離</param>
        public SurfaceHit(Vector3 point, Vector3 normal, float distance) {
            Point = point;
            Normal = normal;
            Distance = distance;
        }
    }
}
