using ActionSequencer;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// 武器の装着位置と発射する弾の表示設定
    /// </summary>
    [CreateAssetMenu(fileName = "dat_act_battle_weapon", menuName = "Sample Engine/Actor/Battle Weapon Actor Data")]
    public sealed class BattleWeaponActorData : ScriptableObject {
        [SerializeField, Tooltip("武器装着点からの武器固有の位置補正")]
        private Vector3 _gripOffset;
        [SerializeField, Tooltip("発射する弾の Prefab")]
        private GameObject _bulletPrefab;
        [SerializeField, Tooltip("射撃時に銃口の発光と発射音を再生するシーケンス")]
        private SequenceClip _shotSequence;
        [SerializeField, Tooltip("レーザーの照射開始時に再生するシーケンス")]
        private SequenceClip _beamStartSequence;
        [SerializeField, Tooltip("レーザーの照射終了時に再生するシーケンス")]
        private SequenceClip _beamEndSequence;

        /// <summary>武器装着点からの武器固有の位置補正</summary>
        public Vector3 GripOffset => _gripOffset;
        /// <summary>弾の生成元</summary>
        public GameObject BulletPrefab => _bulletPrefab;
        /// <summary>発射時のシーケンス</summary>
        public SequenceClip ShotSequence => _shotSequence;
        /// <summary>照射開始時のシーケンス</summary>
        public SequenceClip BeamStartSequence => _beamStartSequence;
        /// <summary>照射終了時のシーケンス</summary>
        public SequenceClip BeamEndSequence => _beamEndSequence;
    }
}
