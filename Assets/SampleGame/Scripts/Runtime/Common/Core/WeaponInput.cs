namespace SampleGame.Core {
    /// <summary>
    /// 一回の戦闘更新で消費する武器入力
    /// </summary>
    public readonly struct WeaponInput {
        /// <summary>射撃要求</summary>
        public bool Shoot { get; }
        /// <summary>パルス要求</summary>
        public bool Pulse { get; }
        /// <summary>手動装填要求</summary>
        public bool Reload { get; }

        /// <summary>
        /// 射撃と装填の要求をまとめる
        /// </summary>
        /// <param name="shoot">射撃要求</param>
        /// <param name="pulse">パルス要求</param>
        /// <param name="reload">手動装填要求</param>
        public WeaponInput(bool shoot, bool pulse, bool reload = false) {
            Shoot = shoot;
            Pulse = pulse;
            Reload = reload;
        }
    }
}
