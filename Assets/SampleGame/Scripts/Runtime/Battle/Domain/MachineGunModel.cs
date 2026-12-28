using System;
using SampleGame.Core;

namespace SampleGame.Battle.Domain {
    /// <summary>
    /// 実弾武器の弾数と連射間隔を管理する
    /// </summary>
    public sealed class MachineGunModel : WeaponModel {
        private int _ammo;
        private float _shotDelay;

        /// <summary>実弾武器の定義</summary>
        public new IBattleMachineGunMaster Master => (IBattleMachineGunMaster)base.Master;
        /// <inheritdoc/>
        public override int Ammo => _ammo;

        /// <summary>
        /// 弾倉を満たして武器を用意する
        /// </summary>
        /// <param name="master">武器の定義</param>
        public MachineGunModel(IBattleMachineGunMaster master) : base(master) {
            Refill();
        }

        /// <inheritdoc/>
        public override void Refill() {
            _ammo = Master.Magazine;
            Reload = 0;
        }

        /// <inheritdoc/>
        protected override void TickWeapon(float seconds, WeaponInput input, bool held, int? targetId, Action<int, int> applyDamage) {
            _shotDelay -= seconds;
            if (Reload > 0.0f) {
                Reload = Math.Max(0.0f, Reload - seconds);
                if (Reload == 0.0f) {
                    _ammo = Master.Magazine;
                }
            }

            if (input.Reload && Ammo < Master.Magazine && Reload <= 0.0f) {
                Reload = Master.ReloadDuration;
            }

            if (Reload > 0.0f || !input.Shoot || _shotDelay > 0.0f || _ammo == 0) {
                return;
            }

            Fired = true;
            _shotDelay = Master.Interval + Math.Max(-Math.Min(seconds, Master.Interval * 0.5f), _shotDelay);
            if (--_ammo == 0) {
                Reload = Master.ReloadDuration;
            }
        }
    }
}
