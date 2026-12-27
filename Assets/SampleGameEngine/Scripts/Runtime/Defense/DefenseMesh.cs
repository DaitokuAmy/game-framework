using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SampleGameEngine {
    /// <summary>
    /// 立体と発光ラインを一つの頂点カラー付きメッシュへまとめる
    /// </summary>
    internal sealed class DefenseMesh : IDisposable {
        private readonly List<Vector3> _vertices = new();
        private readonly List<Color32> _colors = new();
        private readonly List<Vector2> _uvs = new();
        private readonly List<int> _indices = new();
        private readonly GameObject _root;
        private readonly Mesh _mesh;

        /// <summary>
        /// 戦場と同じシーンに描画先を作る
        /// </summary>
        /// <param name="parent">戦場の表示ルート</param>
        /// <param name="material">頂点カラーを表示する共有マテリアル</param>
        /// <param name="name">描画先の名前</param>
        public DefenseMesh(Transform parent, Material material, string name) {
            _root = new GameObject(name);
            _root.transform.SetParent(parent, false);
            _mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            _mesh.MarkDynamic();
            _root.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = _root.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.sharedMaterial = material;
        }

        /// <inheritdoc/>
        public void Dispose() {
            UnityEngine.Object.Destroy(_mesh);
            UnityEngine.Object.Destroy(_root);
        }

        /// <summary>
        /// 頂点とインデックスを描画に反映する
        /// </summary>
        public void Submit() {
            _mesh.Clear();
            _mesh.SetVertices(_vertices);
            _mesh.SetColors(_colors);
            _mesh.SetUVs(0, _uvs);
            _mesh.SetTriangles(_indices, 0);
            _vertices.Clear();
            _colors.Clear();
            _uvs.Clear();
            _indices.Clear();
        }

        /// <summary>
        /// 指定した軸に沿って八面体を描く
        /// </summary>
        /// <param name="center">中心</param>
        /// <param name="x">左右の半径ベクトル</param>
        /// <param name="y">上下の半径ベクトル</param>
        /// <param name="z">前後の半径ベクトル</param>
        /// <param name="color">頂点色</param>
        public void Gem(Vector3 center, Vector3 x, Vector3 y, Vector3 z, Color32 color) {
            int i = _vertices.Count;
            _vertices.Add(center + x);
            _vertices.Add(center + z);
            _vertices.Add(center - x);
            _vertices.Add(center - z);
            _vertices.Add(center + y);
            _vertices.Add(center - y);
            for (int j = 0; j < 6; j++) {
                _colors.Add(color);
                _uvs.Add(Vector2.zero);
            }

            for (int j = 0; j < 4; j++) {
                int next = i + (j + 1) % 4;
                Triangle(i + 4, next, i + j);
                Triangle(i + 5, i + j, next);
            }
        }

        /// <summary>
        /// カメラに正対する発光の中心と半径を渡す
        /// </summary>
        /// <param name="center">発光位置</param>
        /// <param name="radius">半径</param>
        /// <param name="color">発光色</param>
        public void Flare(Vector3 center, float radius, Color32 color) {
            int first = _vertices.Count;
            var right = Vector3.right * radius;
            var up = Vector3.up * radius;
            Quad(center - right - up, center + right - up, center + right + up, center - right + up, color);
            _uvs[first] = new Vector2(-radius, -radius);
            _uvs[first + 1] = new Vector2(radius, -radius);
            _uvs[first + 2] = new Vector2(radius, radius);
            _uvs[first + 3] = new Vector2(-radius, radius);
        }

        /// <summary>
        /// 交差する二枚の帯で線を描く
        /// </summary>
        /// <param name="start">始点</param>
        /// <param name="end">終点</param>
        /// <param name="width">線の半幅</param>
        /// <param name="color">頂点色</param>
        public void Beam(Vector3 start, Vector3 end, float width, Color32 color) {
            var axis = (end - start).normalized;
            var right = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.95f ? Vector3.right : Vector3.up).normalized * width;
            var up = Vector3.Cross(axis, right);
            Quad(start + right, start - right, end - right, end + right, color);
            Quad(start + up, start - up, end - up, end + up, color);
        }

        /// <summary>
        /// 水平面上にリングを描く
        /// </summary>
        /// <param name="center">中心</param>
        /// <param name="radius">半径</param>
        /// <param name="width">線幅</param>
        /// <param name="color">頂点色</param>
        /// <param name="sides">分割数</param>
        public void Ring(Vector3 center, float radius, float width, Color32 color, int sides = 32) {
            var last = Vector3.forward;
            for (int i = 1; i <= sides; i++) {
                float angle = i * 2.0f * Mathf.PI / sides;
                var next = new Vector3(Mathf.Sin(angle), 0.0f, Mathf.Cos(angle));
                Quad(center + last * radius, center + last * (radius + width), center + next * (radius + width), center + next * radius, color);
                last = next;
            }
        }

        /// <summary>
        /// 四辺形を追加する
        /// </summary>
        /// <param name="a">第一頂点</param>
        /// <param name="b">第二頂点</param>
        /// <param name="c">第三頂点</param>
        /// <param name="d">第四頂点</param>
        /// <param name="color">頂点色</param>
        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 color) {
            int i = _vertices.Count;
            _vertices.Add(a);
            _vertices.Add(b);
            _vertices.Add(c);
            _vertices.Add(d);
            for (int j = 0; j < 4; j++) {
                _colors.Add(color);
                _uvs.Add(Vector2.zero);
            }

            Triangle(i, i + 1, i + 2);
            Triangle(i, i + 2, i + 3);
        }

        /// <summary>
        /// 三角形のインデックスを追加する
        /// </summary>
        /// <param name="a">第一頂点</param>
        /// <param name="b">第二頂点</param>
        /// <param name="c">第三頂点</param>
        private void Triangle(int a, int b, int c) {
            _indices.Add(a);
            _indices.Add(b);
            _indices.Add(c);
        }
    }
}
