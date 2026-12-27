using System;
using SampleGame.Core;

namespace SampleGame.Battle.Domain {
    /// <summary>
    /// 主武器の残弾、装填と射撃間隔を管理する
    /// </summary>
    public sealed class WeaponModel {
        private WeaponInput _pendingInput;
        private float _shotDelay;

        /// <summary>主武器の定義</summary>
        public IBattleWeaponMaster Master { get; }
        /// <summary>残弾数</summary>
        public int Ammo { get; private set; }
        /// <summary>装填完了までの残り秒数</summary>
        public float Reload { get; private set; }
        /// <summary>パルスの効果半径（m）</summary>
        public float PulseRadius => 16.0f;
        /// <summary>パルスの再使用までの残り秒数</summary>
        public float Pulse { get; private set; }
        /// <summary>この更新で発射したか</summary>
        public bool Fired { get; private set; }
        /// <summary>この更新でパルスを使ったか</summary>
        public bool Discharged { get; private set; }

        /// <summary>
        /// 装填済みの武器を用意する
        /// </summary>
        /// <param name="master">主武器の定義</param>
        public WeaponModel(IBattleWeaponMaster master) {
            Master = master;
            Refill();
        }

        /// <summary>
        /// ウェーブ終了時に弾を補充する
        /// </summary>
        public void Refill() {
            Ammo = Master.Magazine;
            Reload = 0.0f;
        }

        /// <summary>
        /// 次の更新に使用する武器入力を記録する
        /// </summary>
        /// <param name="input">最新の入力</param>
        public void SetInput(WeaponInput input) => _pendingInput = input;

        /// <summary>
        /// 装填、パルス、発射要求を順に処理する
        /// </summary>
        /// <param name="seconds">経過秒数。停止中はゼロ</param>
        /// <param name="allowInput">新たな武器操作を受け付けるか</param>
        public void Tick(float seconds, bool allowInput) {
            var input = allowInput ? _pendingInput : default;
            _pendingInput = default;
            Fired = false;
            Discharged = false;
            if (seconds <= 0.0f) {
                return;
            }

            Pulse = Math.Max(0.0f, Pulse - seconds);
            _shotDelay -= seconds;
            if (Reload > 0.0f) {
                Reload = Math.Max(0.0f, Reload - seconds);
                if (Reload == 0.0f) {
                    Ammo = Master.Magazine;
                }
            }

            if (input.Reload && Ammo < Master.Magazine && Reload <= 0.0f) {
                Reload = Master.ReloadDuration;
            }

            if (input.Pulse && Pulse <= 0.0f) {
                Discharged = true;
                Pulse = 9.0f;
            }

            if (Reload > 0.0f || !input.Shoot || _shotDelay > 0.0f || Ammo == 0) {
                return;
            }

            Fired = true;
            _shotDelay = Master.Interval + Math.Max(-Math.Min(seconds, Master.Interval * 0.5f), _shotDelay);
            if (--Ammo == 0) {
                Reload = Master.ReloadDuration;
            }
        }
    }
}
