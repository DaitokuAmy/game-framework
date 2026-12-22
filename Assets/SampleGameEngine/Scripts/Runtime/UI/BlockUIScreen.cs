using System;
using System.Collections.Generic;
using System.Linq;
using GameFramework;
using GameFramework.UISystem;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// GraphicsRaycastをブロックするUIScreen
    /// </summary>
    public sealed class BlockUIScreen : UIScreen {
        /// <summary>
        /// ブロックのハンドル
        /// </summary>
        public struct Handle : IDisposable {
            private BlockInfo _blockInfo;
            private BlockUIScreen _blockUIScreen;

            /// <summary>
            /// コンストラクタ
            /// </summary>
            /// <param name="blockUIScreen">入力遮断を管理する Screen</param>
            /// <param name="blockInfo">解除対象のブロック情報</param>
            public Handle(BlockUIScreen blockUIScreen, BlockInfo blockInfo) {
                _blockInfo = blockInfo;
                _blockUIScreen = blockUIScreen;
            }

            /// <summary>
            /// ブロックを止める
            /// </summary>
            public void Dispose() {
                if (_blockUIScreen != null && _blockInfo != null) {
                    _blockUIScreen.DecrementBlockCount(_blockInfo);
                    _blockUIScreen = null;
                    _blockInfo = null;
                }
            }
        }

        /// <summary>
        /// ブロック情報
        /// </summary>
        public class BlockInfo {
            /// <summary>入力を遮断する Canvas の描画順</summary>
            public int BlockOrder;
        }

        [SerializeField, Tooltip("オーダー変更用")]
        private Canvas _canvas;

        // ブロック情報
        private readonly List<BlockInfo> _blockInfos = new();

        /// <summary>
        /// ブロックを開始する
        /// </summary>
        /// <param name="order">入力を遮断する Canvas の描画順</param>
        public Handle StartBlocking(int order = 1000) {
            var blockInfo = IncrementBlockCount(order);
            return new Handle(this, blockInfo);
        }

        /// <summary>
        /// ブロックを止める
        /// </summary>
        public void ClearBlockingAll() {
            _blockInfos.Clear();
            UpdateBlocking();
        }

        /// <summary>
        /// 初期化処理
        /// </summary>
        protected override void InitializeInternal(IScope scope) {
            base.InitializeInternal(scope);
            if (CanvasGroup != null) {
                CanvasGroup.alpha = 0;
                CanvasGroup.interactable = true;
            }

            UpdateBlocking();
        }

        /// <summary>
        /// ブロックしている回数を増やす
        /// </summary>
        private BlockInfo IncrementBlockCount(int order) {
            var blockInfo = new BlockInfo { BlockOrder = order };
            _blockInfos.Add(blockInfo);
            UpdateBlocking();
            return blockInfo;
        }

        /// <summary>
        /// ブロックしている回数を減らす
        /// </summary>
        private void DecrementBlockCount(BlockInfo blockInfo) {
            if (!_blockInfos.Remove(blockInfo)) {
                return;
            }

            UpdateBlocking();
        }

        /// <summary>
        /// ブロック状態を更新する
        /// </summary>
        private void UpdateBlocking() {
            var blocking = _blockInfos.Count > 0;
            if (CanvasGroup != null) {
                CanvasGroup.blocksRaycasts = blocking;
            }

            if (_canvas != null && blocking) {
                var order = _blockInfos.Max(x => x.BlockOrder);
                _canvas.sortingOrder = order;
            }
        }
    }
}