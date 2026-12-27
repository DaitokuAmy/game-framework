using System.Numerics;

namespace SampleGame.Core {
    /// <summary>
    /// 飛行機械一機分の観測値
    /// </summary>
    public interface IEnemyState {
        /// <summary>出現順に割り振る番号</summary>
        int Id { get; }
        /// <summary>機種</summary>
        DroneType Type { get; }
        /// <summary>機体中心</summary>
        Vector3 Position { get; }
        /// <summary>爆撃予定地点</summary>
        Vector3 Target { get; }
        /// <summary>残り耐久値</summary>
        int Health { get; }
        /// <summary>耐久値の上限</summary>
        int MaxHealth { get; }
        /// <summary>被弾表示中か</summary>
        bool IsFlashing { get; }
        /// <summary>着弾予告の残り時間の割合。予告外はゼロ</summary>
        float WarningRatio { get; }
        /// <summary>予告とダメージに使用する半径</summary>
        float BlastRadius { get; }
    }
}
