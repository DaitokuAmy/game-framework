using System.Numerics;

namespace SampleGame.Core {
    /// <summary>
    /// 一回の判定で参照する位置、照準、武器入力
    /// </summary>
    public readonly struct DefenseInput {
        /// <summary>プレイヤーの足元</summary>
        public Vector3 Player { get; }
        /// <summary>照準の起点</summary>
        public Vector3 Origin { get; }
        /// <summary>照準の単位方向</summary>
        public Vector3 Direction { get; }
        /// <summary>遮蔽物までの射程</summary>
        public float Range { get; }
        /// <summary>射撃要求</summary>
        public bool Shoot { get; }
        /// <summary>パルス要求</summary>
        public bool Pulse { get; }
        /// <summary>手動装填要求</summary>
        public bool Reload { get; }

        /// <summary>
        /// 観測値と要求を同じタイミングで固定する
        /// </summary>
        /// <param name="player">プレイヤーの足元</param>
        /// <param name="origin">照準の起点</param>
        /// <param name="direction">照準の単位方向</param>
        /// <param name="range">遮蔽物までの射程</param>
        /// <param name="shoot">射撃要求</param>
        /// <param name="pulse">パルス要求</param>
        /// <param name="reload">手動装填要求</param>
        public DefenseInput(Vector3 player, Vector3 origin, Vector3 direction, float range, bool shoot, bool pulse, bool reload = false) {
            Player = player;
            Origin = origin;
            Direction = direction;
            Range = range;
            Shoot = shoot;
            Pulse = pulse;
            Reload = reload;
        }
    }
}
