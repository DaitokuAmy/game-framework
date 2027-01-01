using System;
using SampleGame.Core;

namespace SampleGame.Battle.Domain {
    /// <summary>
    /// 武器種別に共通する入力、装填とパルスを管理する
    /// </summary>
    public abstract class WeaponModel {
        private WeaponInput _pendingInput;

        /// <summary>武器の定義</summary>
        public IBattleWeaponMaster Master { get; }
        /// <summary>残弾数</summary>
        public virtual int Ammo => 0;
        /// <summary>エネルギー残量の割合</summary>
        public virtual float EnergyRatio => 0;
        /// <summary>レーザー照射中か</summary>
        public virtual bool Beaming => false;
        /// <summary>装填後に発射の押し直しが必要か</summary>
        public virtual bool RequiresRelease => false;
        /// <summary>装填完了までの残り秒数</summary>
        public float Reload { get; protected set; }
        /// <summary>パルスの効果半径（m）</summary>
        public float PulseRadius => 16.0f;
        /// <summary>パルスの再使用までの残り秒数</summary>
        public float Pulse { get; private set; }
        /// <summary>この更新で発射したか</summary>
        public bool Fired { get; protected set; }
        /// <summary>この更新でパルスを使ったか</summary>
        public bool Discharged { get; private set; }

        /// <summary>
        /// 武器の定義を受け取る
        /// </summary>
        /// <param name="master">武器の定義</param>
        protected WeaponModel(IBattleWeaponMaster master) {
            Master = master;
        }

        /// <summary>
        /// ウェーブ終了時に武器を補充する
        /// </summary>
        public abstract void Refill();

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
        /// <param name="targetId">ビームが接触した敵の個体 ID</param>
        /// <param name="applyDamage">レーザーの命中を反映する処理</param>
        public void Tick(float seconds, bool allowInput, int? targetId, Action<int, int> applyDamage) {
            var held = _pendingInput.Shoot;
            var input = allowInput ? _pendingInput : default;
            _pendingInput = default;
            Fired = false;
            Discharged = false;
            if (seconds <= 0.0f) {
                StopFiring();
                return;
            }

            Pulse = Math.Max(0.0f, Pulse - seconds);
            if (input.Pulse && Pulse <= 0.0f) {
                Discharged = true;
                Pulse = 9.0f;
            }

            TickWeapon(seconds, input, held, targetId, applyDamage);
        }

        /// <summary>
        /// 武器種別ごとに発射を停止する
        /// </summary>
        protected virtual void StopFiring() { }

        /// <summary>
        /// 武器種別ごとの装填と発射を処理する
        /// </summary>
        /// <param name="seconds">経過秒数</param>
        /// <param name="input">許可された入力</param>
        /// <param name="held">実際の発射保持状態</param>
        /// <param name="targetId">ビームが接触した敵の個体 ID</param>
        /// <param name="applyDamage">レーザーの命中を反映する処理</param>
        protected abstract void TickWeapon(float seconds, WeaponInput input, bool held, int? targetId, Action<int, int> applyDamage);
    }
}
