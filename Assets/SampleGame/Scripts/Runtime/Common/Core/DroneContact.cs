using System.Numerics;

namespace SampleGame.Core {
    /// <summary>
    /// 飛行機械の種類
    /// </summary>
    public enum DroneType {
        /// <summary>中継機へ突入する機体</summary>
        Striker,
        /// <summary>足元を狙う機体</summary>
        Sniper,
        /// <summary>最終波の指揮機</summary>
        Commander
    }

    /// <summary>
    /// 飛行機械一機分の観測値
    /// </summary>
    public struct DroneContact {
        /// <summary>出現順に割り振る番号</summary>
        public int Id;
        /// <summary>機種</summary>
        public DroneType Type;
        /// <summary>機体中心</summary>
        public Vector3 Position;
        /// <summary>爆撃予定地点</summary>
        public Vector3 Target;
        /// <summary>爆撃までの残り秒数</summary>
        public float Delay;
        /// <summary>残り耐久値</summary>
        public int Health;
        /// <summary>耐久値の上限</summary>
        public int MaxHealth;
        /// <summary>被弾表示の残り秒数</summary>
        public float Flash;
        /// <summary>着弾予告中か</summary>
        public bool Warning => Type != DroneType.Striker && Delay <= 1.6f;
    }
}
