using System;
using System.Numerics;

namespace SampleGame.Battle.Domain {
    /// <summary>
    /// 防衛対象の中継機の位置と耐久を保持する
    /// </summary>
    public sealed class RelayModel {
        private const int MaxIntegrity = 100;

        /// <summary>中継機の位置</summary>
        public Vector3 Position { get; }
        /// <summary>中継機の残り耐久率</summary>
        public int Integrity { get; private set; } = MaxIntegrity;

        /// <summary>
        /// 指定位置に最大耐久の中継機を作る
        /// </summary>
        /// <param name="position">中継機の位置</param>
        public RelayModel(Vector3 position) => Position = position;

        /// <summary>
        /// 中継機の耐久を減らす
        /// </summary>
        /// <param name="amount">減少量</param>
        internal void Damage(int amount) => Integrity = Math.Max(0, Integrity - amount);

        /// <summary>
        /// 中継機の耐久を回復する
        /// </summary>
        /// <param name="amount">回復量</param>
        internal void Repair(int amount) => Integrity = Math.Min(MaxIntegrity, Integrity + amount);
    }
}
