using System.Collections.Generic;
using System.Numerics;

namespace SampleGame.Core {
    /// <summary>
    /// 一回の戦闘更新から次の更新まで参照できる防衛状況
    /// </summary>
    public interface IBattleState {
        /// <summary>出撃条件</summary>
        SortiePlan Plan { get; }
        /// <summary>出撃時に確定した装備と敵編成</summary>
        BattleRoster Roster { get; }
        /// <summary>中継機の基準点</summary>
        Vector3 Relay { get; }
        /// <summary>進行中の波</summary>
        int Wave { get; }
        /// <summary>待機中を含む残り機数</summary>
        int Remaining { get; }
        /// <summary>次の波までの秒数</summary>
        float Countdown { get; }
        /// <summary>中継機耐久率</summary>
        int Integrity { get; }
        /// <summary>プレイヤーの残り装甲</summary>
        int Armor { get; }
        /// <summary>プレイヤーが回避動作中か</summary>
        bool IsDodging { get; }
        /// <summary>残弾数</summary>
        int Ammo { get; }
        /// <summary>レーザー残量の割合</summary>
        float EnergyRatio { get; }
        /// <summary>照射中か</summary>
        bool Beaming { get; }
        /// <summary>発射の解除待ちか</summary>
        bool RequiresRelease { get; }
        /// <summary>装填完了までの秒数</summary>
        float Reload { get; }
        /// <summary>パルスの再使用までの秒数</summary>
        float Pulse { get; }
        /// <summary>パルスの効果半径（m）</summary>
        float PulseRadius { get; }
        /// <summary>撃破数</summary>
        int Kills { get; }
        /// <summary>得点</summary>
        int Score { get; }
        /// <summary>決着済みか</summary>
        bool Finished { get; }
        /// <summary>防衛に成功したか</summary>
        bool Won { get; }
        /// <summary>発射したか</summary>
        bool Fired { get; }
        /// <summary>射撃が命中したか</summary>
        bool Hit { get; }
        /// <summary>パルスを使用したか</summary>
        bool Discharged { get; }
        /// <summary>この更新で退場した個体 ID</summary>
        IReadOnlyList<int> RemovedEnemyIds { get; }
        /// <summary>飛行中の機体</summary>
        IReadOnlyList<IEnemyState> Enemies { get; }
        /// <summary>この更新での爆発地点</summary>
        IReadOnlyList<Vector3> Explosions { get; }
    }
}
