using UnityEngine;

namespace GameFramework.UISystem {
    /// <summary>
    /// UI グラデーション用の座標計算補助
    /// </summary>
    internal static class UIGradientUtility {
        private static readonly Vector2[] s_textVertexNormalizedPositions = {
            Vector2.up,
            Vector2.one,
            Vector2.right,
            Vector2.zero,
        };

        private static readonly Vector2[] s_tmpTextVertexNormalizedPositions = {
            Vector2.zero,
            Vector2.up,
            Vector2.one,
            Vector2.right,
        };

        /// <summary>
        /// UI ローカル座標を正規化座標へ変換する 2x3 行列
        /// </summary>
        internal readonly struct Matrix2x3 {
            private readonly float _m00;
            private readonly float _m01;
            private readonly float _m02;
            private readonly float _m10;
            private readonly float _m11;
            private readonly float _m12;

            /// <summary>
            /// 行列を初期化する
            /// </summary>
            /// <param name="m00">1 行 1 列</param>
            /// <param name="m01">1 行 2 列</param>
            /// <param name="m02">1 行 3 列</param>
            /// <param name="m10">2 行 1 列</param>
            /// <param name="m11">2 行 2 列</param>
            /// <param name="m12">2 行 3 列</param>
            internal Matrix2x3(float m00, float m01, float m02, float m10, float m11, float m12) {
                _m00 = m00;
                _m01 = m01;
                _m02 = m02;
                _m10 = m10;
                _m11 = m11;
                _m12 = m12;
            }

            /// <summary>
            /// 行列と 2 次元ベクトルを乗算する
            /// </summary>
            /// <param name="matrix">変換行列</param>
            /// <param name="vector">入力ベクトル</param>
            /// <returns>変換後ベクトル</returns>
            public static Vector2 operator *(Matrix2x3 matrix, Vector2 vector) {
                var x = (matrix._m00 * vector.x) - (matrix._m01 * vector.y) + matrix._m02;
                var y = (matrix._m10 * vector.x) + (matrix._m11 * vector.y) + matrix._m12;
                return new Vector2(x, y);
            }
        }

        /// <summary>
        /// 指定角度の方向ベクトルを返す
        /// </summary>
        /// <param name="angle">角度</param>
        /// <returns>正規化済み方向ベクトル</returns>
        internal static Vector2 RotationDirection(float angle) {
            var angleRadians = angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angleRadians), Mathf.Sin(angleRadians));
        }

        /// <summary>
        /// Text 1 文字を構成する頂点インデックスから正規化座標を返す
        /// </summary>
        /// <param name="vertexIndex">頂点インデックス</param>
        /// <returns>文字ローカルの 0-1 正規化座標</returns>
        internal static Vector2 GetTextNormalizedPosition(int vertexIndex) {
            return s_textVertexNormalizedPositions[vertexIndex % s_textVertexNormalizedPositions.Length];
        }

        /// <summary>
        /// TMP 1 文字を構成する頂点インデックスから正規化座標を返す
        /// </summary>
        /// <param name="vertexIndex">頂点インデックス</param>
        /// <returns>文字ローカルの 0-1 正規化座標</returns>
        internal static Vector2 GetTmpTextNormalizedPosition(int vertexIndex) {
            return s_tmpTextVertexNormalizedPositions[vertexIndex % s_tmpTextVertexNormalizedPositions.Length];
        }

        /// <summary>
        /// Rect を基準にローカル座標を正規化座標へ変換する行列を返す
        /// </summary>
        /// <param name="rect">対象 Rect</param>
        /// <param name="direction">グラデーション方向</param>
        /// <returns>変換行列</returns>
        internal static Matrix2x3 CreateLocalPositionMatrix(Rect rect, Vector2 direction) {
            var rectSize = rect.size;
            var rectMin = rect.min;
            const float center = 0.5f;

            var axisX = (rectMin.x / rectSize.x) + center;
            var axisY = (rectMin.y / rectSize.y) + center;
            var cos = direction.x;
            var sin = direction.y;
            var m00 = cos / rectSize.x;
            var m01 = sin / rectSize.y;
            var m02 = -((axisX * cos) - (axisY * sin) - center);
            var m10 = sin / rectSize.x;
            var m11 = cos / rectSize.y;
            var m12 = -((axisX * sin) + (axisY * cos) - center);
            return new Matrix2x3(m00, m01, m02, m10, m11, m12);
        }

        /// <summary>
        /// アスペクト比に応じて方向ベクトルを補正する
        /// </summary>
        /// <param name="rect">対象 Rect</param>
        /// <param name="direction">補正前方向ベクトル</param>
        /// <returns>補正後方向ベクトル</returns>
        internal static Vector2 CompensateAspectRatio(Rect rect, Vector2 direction) {
            if (Mathf.Approximately(rect.width, 0.0f) || Mathf.Approximately(rect.height, 0.0f)) {
                return direction;
            }

            var ratio = rect.height / rect.width;
            direction.x *= ratio;
            return direction.normalized;
        }

        /// <summary>
        /// 4 隅の色を双線形補間する
        /// </summary>
        /// <param name="bottomLeft">左下色</param>
        /// <param name="bottomRight">右下色</param>
        /// <param name="topLeft">左上色</param>
        /// <param name="topRight">右上色</param>
        /// <param name="position">0-1 正規化座標</param>
        /// <returns>補間色</returns>
        internal static Color Bilerp(Color bottomLeft, Color bottomRight, Color topLeft, Color topRight, Vector2 position) {
            var bottom = Color.LerpUnclamped(bottomLeft, bottomRight, position.x);
            var top = Color.LerpUnclamped(topLeft, topRight, position.x);
            return Color.LerpUnclamped(bottom, top, position.y);
        }

        /// <summary>
        /// Color32 へ tint を乗算した結果を返す
        /// </summary>
        /// <param name="baseColor">元の色</param>
        /// <param name="tintColor">乗算する色</param>
        /// <returns>乗算後の色</returns>
        internal static Color32 MultiplyColor(Color32 baseColor, Color tintColor) {
            return (Color)baseColor * tintColor;
        }
    }
}
