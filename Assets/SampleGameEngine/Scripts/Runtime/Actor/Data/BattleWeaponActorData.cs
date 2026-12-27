using ActionSequencer;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// 武器の装着位置と発射する弾の表示設定
    /// </summary>
    [CreateAssetMenu(fileName = "dat_act_battle_weapon", menuName = "Sample Engine/Actor/Battle Weapon Actor Data")]
    public sealed class BattleWeaponActorData : ScriptableObject {
        [SerializeField, Tooltip("右手を基準とする武器のローカル位置")]
        private Vector3 _gripOffset;
        [SerializeField, Tooltip("発射する弾の Prefab")]
        private GameObject _bulletPrefab;
        [SerializeField, Tooltip("射撃時に銃口の発光と発射音を再生するシーケンス")]
        private SequenceClip _shotSequence;

        /// <summary>右手を基準とする武器のローカル位置</summary>
        public Vector3 GripOffset => _gripOffset;
        /// <summary>弾の生成元</summary>
        public GameObject BulletPrefab => _bulletPrefab;
        /// <summary>発射時のシーケンス</summary>
        public SequenceClip ShotSequence => _shotSequence;
    }
}
