using SampleGameEngine;
using UnityEngine;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// バトルで共有する演出の設定
    /// </summary>
    public interface IBattleConfig {
        /// <summary>決着から戦果演出を始めるまでの待ち時間（秒）</summary>
        float ResultDelaySeconds { get; }
        /// <summary>着弾予告のVfx Prefab</summary>
        GameObject ImpactWarningPrefab { get; }
        /// <summary>ExplosionPrefab の設定</summary>
        GameObject ExplosionPrefab { get; }
        /// <summary>PulsePrefab の設定</summary>
        GameObject PulsePrefab { get; }
        /// <summary>BGM キューシートのアセットキー</summary>
        string MusicCueSheetKey { get; }
        /// <summary>SE キューシートのアセットキー一覧</summary>
        string[] EffectCueSheetKeys { get; }
        /// <summary>爆発音のキュー</summary>
        SeBattle ExplosionCue { get; }
        /// <summary>パルス音のキュー</summary>
        SeBattle PulseCue { get; }
    }
}
