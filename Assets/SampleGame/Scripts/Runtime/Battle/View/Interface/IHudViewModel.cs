using System.Collections.Generic;
using GameFramework;
using UnityEngine;

namespace SampleGame.Battle.View {
    /// <summary>
    /// 防衛戦の各計器が購読する表示値
    /// </summary>
    public interface IHudViewModel {
        /// <summary>難易度、増援と戦果</summary>
        IReadOnlyObservableProperty<(string Rank, int Wave, float Countdown, int Remaining, int Kills, int Score)> Mission { get; }
        /// <summary>装甲と中継機の耐久</summary>
        IReadOnlyObservableProperty<(int Armor, int Maximum, int Integrity)> Health { get; }
        /// <summary>武器とパルスの使用状況</summary>
        IReadOnlyObservableProperty<(string Name, int Ammo, int Capacity, float Reload, float Duration, float Pulse, bool Laser, bool RequiresRelease)> Weapon { get; }
        /// <summary>指揮機の耐久率と危険範囲の警告</summary>
        IReadOnlyObservableProperty<(float CommanderHealth, bool Danger)> Warning { get; }
        /// <summary>確定した戦果。戦闘中は未設定</summary>
        IReadOnlyObservableProperty<(bool Won, bool ArmorLost, string Rank, string Weapon, int Wave, int Kills, int Integrity, int Score)?> Result { get; }
        /// <summary>戦果演出の進行率</summary>
        IReadOnlyObservableProperty<float> ResultProgress { get; }
        /// <summary>プレイヤーを原点とするレーダー上の位置と種別</summary>
        IReadOnlyList<(Vector2 Offset, RadarContact Type)> Contacts { get; }
        /// <summary>レーダーの投影完了通知</summary>
        IReadOnlyObservableEvent UpdatedContactsEvent { get; }
        /// <summary>射撃の命中通知</summary>
        IReadOnlyObservableEvent HitEvent { get; }
    }
}
